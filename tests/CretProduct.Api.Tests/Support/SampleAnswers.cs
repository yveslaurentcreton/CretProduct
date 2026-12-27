using System.Text.Json.Nodes;
using Api.Products.Types;

namespace Api.Tests.Support;

// What a provider reports about a laptop that does not exist.
internal static class SampleAnswers
{
    public const string Ean = "9520000123451";
    public const string PartNumber = "CB17-512";
    public const string MakerPage = "https://contoso.example/book-17";
    public const string ShopPage = "https://northwind.example/cb17-512";
    public const string DatabasePage = "https://specs.example/contoso-book-17";

    public static string[] AllPages => [MakerPage, ShopPage, DatabasePage];

    public static JsonObject Identify(string partNumber = PartNumber, bool severalMatches = false, params string[] eans) => new()
    {
        ["found"] = true,
        ["severalMatches"] = severalMatches,
        ["product"] = new JsonObject
        {
            ["type"] = "laptop",
            ["brand"] = "Contoso",
            ["model"] = "Book 17",
            ["partNumber"] = partNumber,
            ["eans"] = new JsonArray([.. (eans.Length == 0 ? [Ean] : eans).Select(ean => JsonValue.Create(ean))]),
        },
        ["sources"] = new JsonArray(Source(1, MakerPage, "other", partNumber), Source(2, ShopPage, "shop", partNumber, Ean)),
    };

    public static JsonObject NothingFound() => new()
    {
        ["found"] = false,
        ["severalMatches"] = false,
        ["product"] = new JsonObject { ["type"] = "general", ["brand"] = "", ["model"] = "", ["partNumber"] = "", ["eans"] = new JsonArray() },
        ["sources"] = new JsonArray(),
    };

    // The maker says one USB-C port and Wi-Fi 5; a shop counts a port too many and a database names a newer Wi-Fi.
    public static JsonObject Specify()
    {
        var attributes = new JsonObject(LaptopType.Definition.Attributes.Select(attribute => KeyValuePair.Create(attribute.Key, (JsonNode?)new JsonArray())));
        attributes["memory"] = new JsonArray(Reading(16, "GB", 1, 2));
        attributes["screenSize"] = new JsonArray(Reading(43.9, "cm", 1), Reading(17.3, "inch", 2));
        attributes["usbCPorts"] = new JsonArray(Reading(1, null, 1), Reading(2, null, 2));
        attributes["wifi"] = new JsonArray(Reading("Wi-Fi 5", null, 1, 2), Reading("Wi-Fi 6E", null, 3));
        return new JsonObject
        {
            ["sources"] = new JsonArray(
                Source(1, MakerPage, "other", PartNumber),
                Source(2, ShopPage, "shop", PartNumber, Ean),
                Source(3, DatabasePage, "database", PartNumber)),
            ["attributes"] = attributes,
        };
    }

    public static JsonObject SpecifyFromOneShop()
    {
        var answer = Specify();
        var attributes = answer["attributes"]!.AsObject();
        foreach (var key in new[] { "screenSize", "usbCPorts", "wifi" })
        {
            attributes[key] = new JsonArray();
        }

        attributes["memory"] = new JsonArray(Reading(16, "GB", 2));
        return answer;
    }

    public static JsonObject Source(int id, string url, string kind, params string[] codes) => new()
    {
        ["id"] = id,
        ["url"] = url,
        ["title"] = $"Page {id}",
        ["kind"] = kind,
        ["codes"] = new JsonArray([.. codes.Select(code => JsonValue.Create(code))]),
    };

    private static JsonObject Reading(JsonNode value, string? unit, params int[] sources)
    {
        var reading = new JsonObject { ["value"] = value, ["sources"] = new JsonArray([.. sources.Select(source => JsonValue.Create(source))]) };
        if (unit is not null)
        {
            reading["unit"] = unit;
        }

        return reading;
    }
}
