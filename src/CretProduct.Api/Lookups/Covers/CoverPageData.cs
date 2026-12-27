using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Api.Lookups.Covers;

// What a page of the database says about its game. It carries that as one flat list, in which a field holds the position
// of its value.
internal sealed partial class CoverPageData
{
    private const string Front = "Box - Front";
    private const string Released = "Released";

    private readonly JsonArray _values;
    private readonly JsonObject _game;

    private CoverPageData(JsonArray values, JsonObject game)
    {
        _values = values;
        _game = game;
    }

    public string Name => Text(_game, "name") ?? "";

    // The titles in other regions among them.
    public IEnumerable<string> OtherNames => List(_game, "gameAlternateNames").Select(other => Text(other, "name")).OfType<string>();

    public string? Platform => Value(_game, "platform") is JsonObject platform ? Text(platform, "name") : null;

    // False for what fans made.
    public bool IsReleased => Value(_game, "released") is not JsonObject status || Text(status, "name") == Released;

    public IEnumerable<(string File, string? Region, int Width, int Height)> Fronts => _values.OfType<JsonObject>()
        .Where(picture => Text(picture, "imageTypeName") == Front)
        .Select(picture => (File: Text(picture, "fullGameImageFileName"), Region: Text(picture, "regionName"), Width: Number(picture, "fullGameImageWidth"), Height: Number(picture, "fullGameImageHeight")))
        .Where(front => front.File is not null)
        .Select(front => (front.File!, front.Region, front.Width, front.Height));

    // Null when the page has another form.
    public static CoverPageData? Read(string page)
    {
        try
        {
            return JsonNode.Parse(Data().Match(page).Groups[1].Value) is JsonArray values && values.OfType<JsonObject>().FirstOrDefault(IsGame) is { } game
                ? new CoverPageData(values, game)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsGame(JsonObject item) => item.ContainsKey("gameKey") && item.ContainsKey("platform") && item.ContainsKey("name");

    private JsonNode? Value(JsonObject item, string field) => At(item[field]);

    private JsonNode? At(JsonNode? position) =>
        position is JsonValue value && value.TryGetValue<int>(out var index) && index >= 0 && index < _values.Count ? _values[index] : null;

    private IEnumerable<JsonObject> List(JsonObject item, string field) => Value(item, field) is JsonArray positions ? positions.Select(At).OfType<JsonObject>() : [];

    private string? Text(JsonObject item, string field) => Value(item, field) is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private int Number(JsonObject item, string field) => Value(item, field) is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0;

    [GeneratedRegex("""<script[^>]*id="__NUXT_DATA__"[^>]*>(.*?)</script>""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Data();
}
