using Anthropic.Models.Messages;

namespace Api.Providers.Claude;

internal sealed class ClaudeTranscript(IProgress<int> searches)
{
    private readonly IProgress<int> _searches = searches;
    private readonly HashSet<string> _visitedPages = [];
    private int _searchCount;

    public ProviderUsage Usage { get; private set; } = ProviderUsage.None;

    public void Read(RawMessageStreamEvent streamed)
    {
        if (streamed.TryPickContentBlockStart(out var start) && start.ContentBlock.TryPickWebSearchToolResult(out _))
        {
            _searchCount++;
            _searches.Report(_searchCount);
        }
    }

    public void Read(Message message)
    {
        foreach (var block in message.Content)
        {
            if (block.TryPickWebSearchToolResult(out var search) && search.Content.TryPickWebSearchResultBlocks(out var results))
            {
                _visitedPages.UnionWith(results.Select(result => result.Url));
            }
            else if (block.TryPickWebFetchToolResult(out var fetch) && fetch.Content.TryPickWebFetchBlock(out var page))
            {
                _visitedPages.Add(page.Url);
            }
        }

        var usage = message.Usage;
        Usage = Usage.Add(new ProviderUsage(
            usage.InputTokens + (usage.CacheReadInputTokens ?? 0) + (usage.CacheCreationInputTokens ?? 0),
            usage.OutputTokens,
            (int)(usage.ServerToolUse?.WebSearchRequests ?? 0)));
    }

    // The answer is the last text: what comes before it is talk between the searches.
    public ProviderAnswer ToAnswer(Message message)
    {
        if (message.StopReason?.Value() is var reason && reason != StopReason.EndTurn)
        {
            throw Failed(reason == StopReason.Refusal ? "The model refused to answer." : $"The answer is incomplete ({message.StopReason?.Raw()}).");
        }

        var text = message.Content.Select(block => block.Value).OfType<TextBlock>().LastOrDefault()?.Text;
        return string.IsNullOrWhiteSpace(text) ? throw Failed("The provider sent an empty answer.") : new ProviderAnswer(text, [.. _visitedPages], Usage);
    }

    public ProviderException Failed(string message) => new(message) { Usage = Usage };
}
