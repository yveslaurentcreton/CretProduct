using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Providers.Codex;

internal sealed class CodexEvents(IProgress<int> searches)
{
    private readonly IProgress<int> _searches = searches;
    private readonly HashSet<string> _visitedPages = [];
    private int _searchCount;
    private long _inputTokens;
    private long _outputTokens;

    public string? Error { get; private set; }

    public IReadOnlyList<string> VisitedPages => [.. _visitedPages];

    public ProviderUsage Usage => new(_inputTokens, _outputTokens, _searchCount);

    public void Read(string line)
    {
        if (Parse(line) is not { } message)
        {
            return;
        }

        switch (message["type"]?.ToString())
        {
            case "item.completed" when message["item"] is JsonObject item:
                ReadItem(item);
                break;
            case "turn.completed" when message["usage"] is JsonObject usage:
                _inputTokens += (long?)usage["input_tokens"] ?? 0;
                _outputTokens += (long?)usage["output_tokens"] ?? 0;
                break;
            case "error":
                Error = message["message"]?.ToString();
                break;
            case "turn.failed":
                Error = message["error"]?["message"]?.ToString();
                break;
        }
    }

    private void ReadItem(JsonObject item)
    {
        switch (item["type"]?.ToString())
        {
            case "web_search":
                // Opening a page is reported as a web search as well.
                if (item["action"]?["type"]?.ToString() == "search")
                {
                    _searchCount++;
                    _searches.Report(_searchCount);
                }

                AddPage(item["action"]?["url"]);
                foreach (var result in (item["results"] as JsonArray)?.OfType<JsonObject>() ?? [])
                {
                    AddPage(result["url"]);
                }

                break;
            case "error":
                Error = item["message"]?.ToString();
                break;
        }
    }

    private void AddPage(JsonNode? url)
    {
        if (url is not null)
        {
            _visitedPages.Add(url.ToString());
        }
    }

    private static JsonObject? Parse(string line)
    {
        try
        {
            return line.StartsWith('{') ? JsonNode.Parse(line) as JsonObject : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
