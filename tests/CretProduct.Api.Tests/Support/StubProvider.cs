using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Tests.Support;

internal sealed record ProviderCall(Uri Address, string? Key, JsonObject Body)
{
    public string TaskName => Body["text"]!["format"]!["name"]!.GetValue<string>();
}

// An address that speaks the Responses API and gives the prepared answers, one per call.
internal sealed class StubProvider : HttpMessageHandler
{
    private readonly ConcurrentQueue<Func<CancellationToken, Task<HttpResponseMessage>>> _answers = new();

    public ConcurrentQueue<ProviderCall> Calls { get; } = new();

    public void Answer(JsonNode answer, params string[] visitedPages) => _answers.Enqueue(_ => Task.FromResult(Stream(answer.ToJsonString(), visitedPages)));

    public void AnswerWhen(Task signal, JsonNode answer, params string[] visitedPages) => _answers.Enqueue(async cancellationToken =>
    {
        await signal.WaitAsync(cancellationToken);
        return Stream(answer.ToJsonString(), visitedPages);
    });

    public void Refuse(HttpStatusCode status, string error) =>
        _answers.Enqueue(_ => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(error, Encoding.UTF8, "application/json") }));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
        Calls.Enqueue(new ProviderCall(request.RequestUri!, request.Headers.Authorization?.Parameter, body));
        return _answers.TryDequeue(out var answer) ? await answer(cancellationToken) : new HttpResponseMessage(HttpStatusCode.InternalServerError);
    }

    private static HttpResponseMessage Stream(string answer, string[] visitedPages)
    {
        var search = new
        {
            type = "web_search_call",
            action = new { type = "search", sources = visitedPages.Select(url => new { type = "url", url }) },
        };
        var message = new { type = "message", content = new[] { new { type = "output_text", text = answer } } };
        object[] events =
        [
            new { type = "response.created" },
            new { type = "response.output_item.done", item = search },
            new { type = "response.output_item.done", item = message },
            new { type = "response.completed", response = new { status = "completed", usage = new { input_tokens = 1000, output_tokens = 100 } } },
        ];
        var stream = string.Concat(events.Select(data => $"data: {JsonSerializer.Serialize(data)}\n\n"));
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(stream, Encoding.UTF8, "text/event-stream") };
    }
}
