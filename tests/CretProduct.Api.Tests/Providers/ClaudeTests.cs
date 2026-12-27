using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Api.Providers;
using Api.Providers.Claude;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests.Providers;

public sealed class ClaudeTests : IDisposable
{
    private static readonly ProviderConnection Connection = new(Address: null, "claude-test", ProviderEffort.Low, "sk-test");

    private static readonly ProviderTask Question = new(
        "test",
        "Search the web.",
        "Who?",
        new JsonObject { ["type"] = "object", ["properties"] = new JsonObject(), ["required"] = new JsonArray(), ["additionalProperties"] = false },
        "BE");

    private readonly StubMessages _api = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task AskAsync_AnswerAfterASearch_ReturnsTheLastTextWithPagesAndUsage()
    {
        // Arrange
        _api.Answer("end_turn", Search("https://contoso.example/a"), Text("Let me look."), Text("""{"name":"Contoso"}"""));
        var searches = new List<int>();

        // Act
        var answer = await CreateClient().AskAsync(Connection, Question, new Recorder(searches), Cancellation);

        // Assert
        Assert.Equal("""{"name":"Contoso"}""", answer.Json);
        Assert.Equal(["https://contoso.example/a"], answer.VisitedPages);
        Assert.Equal(new ProviderUsage(160, 20, 1), answer.Usage);
        Assert.Equal([1], searches);
    }

    [Fact]
    public async Task AskAsync_Always_SendsKeySchemaAndCountry()
    {
        // Arrange
        _api.Answer("end_turn", Text("{}"));

        // Act
        await CreateClient().AskAsync(Connection, Question, new Recorder([]), Cancellation);

        // Assert
        var (key, body) = Assert.Single(_api.Calls);
        Assert.Equal("sk-test", key);
        Assert.Equal("json_schema", body["output_config"]!["format"]!["type"]!.GetValue<string>());
        Assert.Equal("low", body["output_config"]!["effort"]!.GetValue<string>());
        Assert.Equal(["web_search", "web_fetch"], body["tools"]!.AsArray().Select(tool => tool!["name"]!.GetValue<string>()));
        Assert.Equal("BE", body["tools"]![0]!["user_location"]!["country"]!.GetValue<string>());
    }

    [Fact]
    public async Task AskAsync_WithPictures_SendsThemWithoutTools()
    {
        // Arrange
        _api.Answer("end_turn", Text("{}"));
        var picture = Path.Combine(Directory.CreateTempSubdirectory("pictures-").FullName, "a.png");
        await File.WriteAllBytesAsync(picture, [1, 2, 3], Cancellation);

        // Act
        await CreateClient().AskAsync(Connection, Question with { Pictures = [picture] }, new Recorder([]), Cancellation);

        // Assert
        var body = Assert.Single(_api.Calls).Body;
        Assert.Null(body["tools"]);
        var content = body["messages"]![0]!["content"]!.AsArray();
        Assert.Equal(["image", "text"], content.Select(part => part!["type"]!.GetValue<string>()));
        Assert.Equal("image/png", content[0]!["source"]!["media_type"]!.GetValue<string>());
        Assert.Equal("AQID", content[0]!["source"]!["data"]!.GetValue<string>());
    }

    [Fact]
    public async Task AskAsync_PausedSearch_IsContinuedAndAddedUp()
    {
        // Arrange
        _api.Answer("pause_turn", Search("https://contoso.example/a"));
        _api.Answer("end_turn", Search("https://contoso.example/b"), Text("{}"));

        // Act
        var answer = await CreateClient().AskAsync(Connection, Question, new Recorder([]), Cancellation);

        // Assert
        Assert.Equal(["https://contoso.example/a", "https://contoso.example/b"], answer.VisitedPages);
        Assert.Equal(new ProviderUsage(320, 40, 2), answer.Usage);
        Assert.Equal(["user", "assistant"], _api.Calls.Last().Body["messages"]!.AsArray().Select(message => message!["role"]!.GetValue<string>()));
    }

    [Theory]
    [InlineData("refusal", "The model refused to answer.")]
    [InlineData("max_tokens", "The answer is incomplete (max_tokens).")]
    public async Task AskAsync_NoCompleteAnswer_FailsWithTheUsage(string stopReason, string expected)
    {
        // Arrange
        _api.Answer(stopReason, Text("{"));

        // Act
        var exception = await Assert.ThrowsAsync<ProviderException>(() => CreateClient().AskAsync(Connection, Question, new Recorder([]), Cancellation));

        // Assert
        Assert.Equal(expected, exception.Message);
        Assert.Equal(160, exception.Usage.InputTokens);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "The provider refused the key.")]
    [InlineData(HttpStatusCode.NotFound, "The provider does not know this model or address.")]
    public async Task AskAsync_Refused_SaysWhy(HttpStatusCode status, string expected)
    {
        // Arrange
        _api.Refuse(status);

        // Act
        var exception = await Assert.ThrowsAsync<ProviderException>(() => CreateClient().AskAsync(Connection, Question, new Recorder([]), Cancellation));

        // Assert
        Assert.Equal(expected, exception.Message);
    }

    private ClaudeClient CreateClient() => new(new StubFactory(_api), NullLogger<ClaudeClient>.Instance);

    private static object Text(string text) => new { type = "text", text };

    private static object Search(string url) => new
    {
        type = "web_search_tool_result",
        tool_use_id = "srvtoolu_1",
        content = new[] { new { type = "web_search_result", url, title = "Page", encrypted_content = "x", page_age = (string?)null } },
    };

    private sealed class Recorder(List<int> values) : IProgress<int>
    {
        public void Report(int value) => values.Add(value);
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubMessages : HttpMessageHandler
    {
        private readonly ConcurrentQueue<HttpResponseMessage> _answers = new();

        public ConcurrentQueue<(string? Key, JsonObject Body)> Calls { get; } = new();

        public void Answer(string stopReason, params object[] blocks)
        {
            var usage = new { input_tokens = 100, cache_read_input_tokens = 50, cache_creation_input_tokens = 10, output_tokens = 1 };
            var searches = blocks.Count(block => JsonSerializer.Serialize(block).Contains("web_search_tool_result", StringComparison.Ordinal));
            List<object> events = [new { type = "message_start", message = new { id = "msg_1", type = "message", role = "assistant", model = "claude-test", content = Array.Empty<object>(), stop_reason = (string?)null, stop_sequence = (string?)null, usage } }];
            foreach (var (index, block) in blocks.Index())
            {
                events.Add(new { type = "content_block_start", index, content_block = block });
                events.Add(new { type = "content_block_stop", index });
            }

            events.Add(new
            {
                type = "message_delta",
                delta = new { stop_reason = stopReason, stop_sequence = (string?)null },
                usage = new { input_tokens = 100, cache_read_input_tokens = 50, cache_creation_input_tokens = 10, output_tokens = 20, server_tool_use = new { web_search_requests = searches, web_fetch_requests = 0 } },
            });
            events.Add(new { type = "message_stop" });
            var stream = string.Concat(events.Select(data =>
            {
                var json = JsonSerializer.Serialize(data);
                return $"event: {JsonNode.Parse(json)!["type"]}\ndata: {json}\n\n";
            }));
            _answers.Enqueue(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(stream, Encoding.UTF8, "text/event-stream") });
        }

        public void Refuse(HttpStatusCode status) =>
            _answers.Enqueue(new HttpResponseMessage(status) { Content = JsonContent.Create(new { type = "error", error = new { type = "error", message = "No." } }) });

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
            Calls.Enqueue((request.Headers.Authorization?.Parameter, body));
            return _answers.TryDequeue(out var answer) ? answer : new HttpResponseMessage(HttpStatusCode.InternalServerError);
        }
    }
}
