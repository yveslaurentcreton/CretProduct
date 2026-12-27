using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Providers.OpenAi;

internal sealed record ResponsesError(string? Code, string? Message)
{
    private const int MaximumLength = 300;

    public static ResponsesError Read(string body)
    {
        try
        {
            return Read(JsonNode.Parse(body)?["error"]);
        }
        catch (JsonException)
        {
            return new ResponsesError(null, null);
        }
    }

    public static ResponsesError Read(JsonNode? error)
    {
        if (error is not JsonObject)
        {
            return new ResponsesError(null, null);
        }

        var message = error["message"]?.ToString();
        return new ResponsesError(
            error["code"]?.ToString() ?? error["type"]?.ToString(),
            message?.Length > MaximumLength ? message[..MaximumLength] : message);
    }
}
