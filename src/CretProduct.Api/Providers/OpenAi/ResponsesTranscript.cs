using System.Text;
using System.Text.Json.Nodes;

namespace Api.Providers.OpenAi;

internal sealed class ResponsesTranscript(IProgress<int> searches)
{
    private readonly IProgress<int> _searches = searches;
    private readonly List<JsonObject> _items = [];
    private JsonObject? _response;
    private int _searchCount;

    public void ReadEvent(JsonObject message)
    {
        switch (message["type"]?.ToString())
        {
            case "response.output_item.done" when message["item"] is JsonObject item:
                Add(item);
                break;
            case "response.completed" or "response.incomplete" or "response.failed" when message["response"] is JsonObject response:
                ReadResponse(response);
                break;
            case "error":
                throw Failed(ResponsesError.Read(message["error"] ?? message));
        }
    }

    public void ReadResponse(JsonObject response)
    {
        _response = response;

        // Some addresses stream the items and leave them out of the final response; others do it the other way round.
        if (_items.Count == 0)
        {
            foreach (var item in ObjectsIn(response["output"]))
            {
                Add(item);
            }
        }
    }

    public ProviderAnswer ToAnswer()
    {
        if (_response is null)
        {
            throw new ProviderException("The connection to the provider ended before the answer was complete.");
        }

        if (_response["error"] is JsonObject error)
        {
            throw Failed(ResponsesError.Read(error));
        }

        if (_response["status"]?.ToString() == "incomplete")
        {
            throw Failed(new ResponsesError(null, $"The answer is incomplete ({_response["incomplete_details"]?["reason"]})."));
        }

        return new ProviderAnswer(ReadText(), ReadVisitedPages(), ReadUsage());
    }

    private void Add(JsonObject item)
    {
        _items.Add(item);
        if (IsSearch(item))
        {
            _searchCount++;
            _searches.Report(_searchCount);
        }
    }

    // Opening a page is a web search call as well, but not a search that is billed.
    private static bool IsSearch(JsonObject item) =>
        item["type"]?.ToString() == "web_search_call" && item["action"]?["type"]?.ToString() is "search" or null;

    private string ReadText()
    {
        var text = new StringBuilder();
        foreach (var part in PartsOfMessages())
        {
            if (part["type"]?.ToString() == "refusal")
            {
                throw Failed(new ResponsesError(null, "The model refused to answer."));
            }

            text.Append(part["text"]?.ToString());
        }

        return text.Length > 0 ? text.ToString() : throw Failed(new ResponsesError(null, "The provider sent an empty answer."));
    }

    private List<string> ReadVisitedPages()
    {
        var actions = _items.Select(item => item["action"]).OfType<JsonObject>().ToList();
        var results = actions.SelectMany(action => ObjectsIn(action["sources"])).Select(source => source["url"]?.ToString());
        var opened = actions.Select(action => action["url"]?.ToString());
        var cited = PartsOfMessages().SelectMany(part => ObjectsIn(part["annotations"])).Select(annotation => annotation["url"]?.ToString());
        return [.. results.Concat(opened).Concat(cited).OfType<string>().Distinct()];
    }

    private ProviderUsage ReadUsage()
    {
        var usage = _response?["usage"];
        return new ProviderUsage(ReadCount(usage?["input_tokens"]), ReadCount(usage?["output_tokens"]), _searchCount);
    }

    private IEnumerable<JsonObject> PartsOfMessages() =>
        _items.Where(item => item["type"]?.ToString() == "message").SelectMany(item => ObjectsIn(item["content"]));

    private ProviderException Failed(ResponsesError error) => new(error.Message ?? "The provider could not finish the answer.") { Usage = ReadUsage() };

    private static IEnumerable<JsonObject> ObjectsIn(JsonNode? node) => (node as JsonArray)?.OfType<JsonObject>() ?? [];

    private static long ReadCount(JsonNode? node) => node is JsonValue value && value.TryGetValue<long>(out var count) ? count : 0;
}
