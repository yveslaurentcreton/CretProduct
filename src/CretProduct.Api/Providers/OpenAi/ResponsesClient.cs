using System.Net;
using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Text.Json.Nodes;
using Api.Pages;

namespace Api.Providers.OpenAi;

internal sealed partial class ResponsesClient(HttpClient http, ILogger<ResponsesClient> logger) : IProviderClient
{
    public const string DefaultAddress = "https://api.openai.com/v1";

    private readonly HttpClient _http = http;
    private readonly ILogger<ResponsesClient> _logger = logger;

    public async Task<ProviderAnswer> AskAsync(ProviderConnection connection, ProviderTask task, IProgress<int> searches, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{(connection.Address ?? DefaultAddress).TrimEnd('/')}/responses");
        request.Content = JsonContent.Create(await BodyOfAsync(connection, task, cancellationToken));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", connection.Key);
        request.Headers.Accept.ParseAdd("text/event-stream");

        try
        {
            // No retry: a second call is billed again.
            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw await FailureOfAsync(response, cancellationToken);
            }

            var transcript = new ResponsesTranscript(searches);
            await ReadAsync(response, transcript, cancellationToken);
            return transcript.ToAnswer();
        }
        catch (HttpRequestException exception)
        {
            throw new ProviderException($"The provider cannot be reached ({exception.HttpRequestError}).", exception);
        }
        catch (IOException exception)
        {
            throw new ProviderException("The connection to the provider was lost.", exception);
        }
        catch (JsonException exception)
        {
            throw new ProviderException("The provider sent an answer that is not JSON.", exception);
        }
    }

    private static async Task<JsonObject> BodyOfAsync(ProviderConnection connection, ProviderTask task, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["model"] = connection.Model,
            ["instructions"] = task.Instructions,
            ["input"] = task.Pictures.Count == 0 ? task.Input : new JsonArray(await MessageWithPicturesAsync(task, cancellationToken)),
            ["store"] = false,
            ["stream"] = true,
            ["reasoning"] = new JsonObject { ["effort"] = connection.Effort.ToString().ToLowerInvariant() },
            ["text"] = new JsonObject
            {
                ["format"] = new JsonObject
                {
                    ["type"] = "json_schema",
                    ["name"] = task.Name,
                    ["strict"] = true,
                    ["schema"] = task.Schema.DeepClone(),
                },
            },
        };
        if (connection.IsFast)
        {
            body["service_tier"] = "priority";
        }

        if (task.SearchesWeb)
        {
            body["tools"] = new JsonArray(WebSearchFor(task.Country));
            body["tool_choice"] = "required";
            body["include"] = new JsonArray("web_search_call.action.sources");
        }

        return body;
    }

    private static async Task<JsonObject> MessageWithPicturesAsync(ProviderTask task, CancellationToken cancellationToken)
    {
        var content = new JsonArray(new JsonObject { ["type"] = "input_text", ["text"] = task.Input });
        foreach (var picture in task.Pictures)
        {
            var data = Convert.ToBase64String(await File.ReadAllBytesAsync(picture, cancellationToken));
            content.Add(new JsonObject { ["type"] = "input_image", ["image_url"] = $"data:{ImageStore.MediaTypeOf(picture)};base64,{data}" });
        }

        return new JsonObject { ["role"] = "user", ["content"] = content };
    }

    private static JsonObject WebSearchFor(string? country)
    {
        var tool = new JsonObject { ["type"] = "web_search" };
        if (country is not null)
        {
            tool["user_location"] = new JsonObject { ["type"] = "approximate", ["country"] = country };
        }

        return tool;
    }

    private static async Task ReadAsync(HttpResponseMessage response, ResponsesTranscript transcript, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        if (response.Content.Headers.ContentType?.MediaType != "text/event-stream")
        {
            transcript.ReadResponse(await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken) as JsonObject ?? throw new JsonException());
            return;
        }

        await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
        {
            if (item.Data.StartsWith('{'))
            {
                transcript.ReadEvent(JsonNode.Parse(item.Data)!.AsObject());
            }
        }
    }

    private async Task<ProviderException> FailureOfAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var error = ResponsesError.Read(await response.Content.ReadAsStringAsync(cancellationToken));
        LogRefused((int)response.StatusCode, error.Code);
        return new ProviderException(response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "The provider refused the key.",
            HttpStatusCode.Forbidden => "The key may not use this model or address.",
            HttpStatusCode.TooManyRequests when error.Code == "insufficient_quota" => "The credit of this key is used up.",
            HttpStatusCode.TooManyRequests => "The provider is busy: too many requests. Try again later.",
            HttpStatusCode.NotFound => $"The provider does not know this model or address. {error.Message}",
            _ => $"The provider answered with HTTP {(int)response.StatusCode}. {error.Message}",
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The provider answered with HTTP {StatusCode}, code {Code}.")]
    private partial void LogRefused(int statusCode, string? code);
}
