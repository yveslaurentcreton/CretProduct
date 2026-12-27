using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Helpers;
using Anthropic.Models.Messages;
using Api.Pages;

namespace Api.Providers.Claude;

internal sealed partial class ClaudeClient(IHttpClientFactory httpClients, ILogger<ClaudeClient> logger) : IProviderClient
{
    private const int MaximumOutputTokens = 32_000;

    // A long search comes back paused, to be continued by sending it again.
    private const int MaximumContinuations = 5;
    private const int MaximumSearches = 10;
    private const int MaximumPages = 10;
    private const int MaximumTokensPerPage = 25_000;

    private readonly IHttpClientFactory _httpClients = httpClients;
    private readonly ILogger<ClaudeClient> _logger = logger;

    public async Task<ProviderAnswer> AskAsync(ProviderConnection connection, ProviderTask task, IProgress<int> searches, CancellationToken cancellationToken)
    {
        using var http = _httpClients.CreateClient(nameof(ClaudeClient));
        using var client = new AnthropicClient { ApiKey = connection.Key, HttpClient = http, Timeout = Timeout.InfiniteTimeSpan };
        var transcript = new ClaudeTranscript(searches);
        try
        {
            var messages = new List<MessageParam> { new UserMessageParam { Content = await ContentOfAsync(task, cancellationToken) } };
            MessageCreateParamsContainer? container = null;
            for (var request = 0; request <= MaximumContinuations; request++)
            {
                var message = await SendAsync(client, ParametersFor(connection, task, messages, container), transcript, cancellationToken);
                if (message.StopReason?.Value() != StopReason.PauseTurn)
                {
                    return transcript.ToAnswer(message);
                }

                messages.Add(new AssistantMessageParam { Content = message.Content.Select(block => new ContentBlockParam(block.Json)).ToList() });
                container = message.Container is { } used ? used.ID : container;
            }

            throw transcript.Failed("The provider kept searching without an answer.");
        }
        catch (AnthropicApiException exception)
        {
            LogRefused((int)exception.StatusCode);
            throw new ProviderException(ReasonOf(exception), exception) { Usage = transcript.Usage };
        }
        catch (Exception exception) when (exception is AnthropicIOException or HttpRequestException or IOException)
        {
            throw new ProviderException("The provider cannot be reached.", exception) { Usage = transcript.Usage };
        }
    }

    private static async Task<Message> SendAsync(AnthropicClient client, MessageCreateParams parameters, ClaudeTranscript transcript, CancellationToken cancellationToken)
    {
        var aggregator = new MessageContentAggregator();
        await foreach (var streamed in client.Messages.CreateStreaming(parameters, cancellationToken).CollectAsync(aggregator))
        {
            transcript.Read(streamed);
        }

        var message = aggregator.Message();
        transcript.Read(message);
        return message;
    }

    private static async Task<List<ContentBlockParam>> ContentOfAsync(ProviderTask task, CancellationToken cancellationToken)
    {
        var content = new List<ContentBlockParam>();
        foreach (var picture in task.Pictures)
        {
            var data = Convert.ToBase64String(await File.ReadAllBytesAsync(picture, cancellationToken));
            var source = new { type = "base64", media_type = ImageStore.MediaTypeOf(picture), data };
            content.Add(new ContentBlockParam(JsonSerializer.SerializeToElement(new { type = "image", source })));
        }

        content.Add(new TextBlockParam { Text = task.Input });
        return content;
    }

    private static MessageCreateParams ParametersFor(ProviderConnection connection, ProviderTask task, List<MessageParam> messages, MessageCreateParamsContainer? container) => new()
    {
        Model = connection.Model,
        MaxTokens = MaximumOutputTokens,
        System = task.Instructions,
        Messages = messages,
        Container = container,
        Tools = !task.SearchesWeb ? null :
        [
            new ToolUnion(new WebSearchTool20260318
            {
                MaxUses = MaximumSearches,
                UserLocation = task.Country is null ? null : new UserLocation { Country = task.Country },
            }),
            new ToolUnion(new WebFetchTool20260318 { MaxUses = MaximumPages, MaxContentTokens = MaximumTokensPerPage }),
        ],
        OutputConfig = new OutputConfig
        {
            Effort = connection.Effort switch
            {
                ProviderEffort.High => Effort.High,
                ProviderEffort.Medium => Effort.Medium,
                _ => Effort.Low,
            },
            Format = new JsonOutputFormat { Schema = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(task.Schema)! },
        },
    };

    private static string ReasonOf(AnthropicApiException exception) => exception switch
    {
        AnthropicUnauthorizedException => "The provider refused the key.",
        AnthropicForbiddenException => "The key may not use this model or address.",
        AnthropicNotFoundException => "The provider does not know this model or address.",
        AnthropicRateLimitException => "The provider is busy: too many requests. Try again later.",
        _ => $"The provider answered with HTTP {(int)exception.StatusCode}.",
    };

    [LoggerMessage(Level = LogLevel.Warning, Message = "The provider answered with HTTP {StatusCode}.")]
    private partial void LogRefused(int statusCode);
}
