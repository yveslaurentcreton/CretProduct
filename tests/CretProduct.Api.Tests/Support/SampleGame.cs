using System.Text.Json;
using System.Text.Json.Nodes;
using Api.Products.Types;

namespace Api.Tests.Support;

// What a provider and the web say about a game that does not exist. A shop sells its limited edition; the cover
// database has the standard one.
internal static class SampleGame
{
    public const string Ean = "9520000123451";
    public const string Code = "SLES-99001";
    public const string ShopPage = "https://northwind.example/sky-harbour";
    public const string CollectorPage = "https://collectors.example/sky-harbour";
    public const string DatabaseResults = "https://gamesdb.launchbox-app.com/games/results/Sky%20Harbour";
    public const string DatabasePage = "https://gamesdb.launchbox-app.com/games/details/77-sky-harbour";

    private const string Pictures = "https://images.launchbox-app.com/";

    public static string[] AllPages => [ShopPage, CollectorPage];

    public static JsonObject Answer(string partNumber = Code, bool severalMatches = false, params (string Name, string PartNumber)[] versions)
    {
        var attributes = new JsonObject(GameType.Definition.Attributes.Select(attribute => KeyValuePair.Create(attribute.Key, (JsonNode?)new JsonArray())));
        attributes["platform"] = Stated("PlayStation 2");
        attributes["region"] = Stated("PAL");
        attributes["edition"] = Stated("Limited Edition");
        attributes["releaseDate"] = Stated("2003-05-02");
        return new JsonObject
        {
            ["found"] = true,
            ["severalMatches"] = severalMatches,
            ["product"] = new JsonObject { ["brand"] = "Contoso Games", ["model"] = "Sky Harbour", ["partNumber"] = partNumber, ["eans"] = new JsonArray(Ean) },
            ["versions"] = new JsonArray([.. versions.Select(version => new JsonObject { ["name"] = version.Name, ["partNumber"] = version.PartNumber, ["ean"] = Ean })]),
            ["sources"] = new JsonArray(SampleAnswers.Source(1, ShopPage, "shop", Ean), SampleAnswers.Source(2, CollectorPage, "database", Ean, partNumber)),
            ["attributes"] = attributes,
        };
    }

    // What the provider sees on the pictures, in their order.
    public static JsonObject Looked(params (string View, string Version)[] pictures) => new()
    {
        ["pictures"] = new JsonArray([.. pictures.Select((picture, index) => new JsonObject
        {
            ["number"] = index + 1,
            ["game"] = true,
            ["view"] = picture.View,
            ["title"] = "Sky Harbour",
            ["seen"] = $"Picture {index + 1}",
            ["version"] = picture.Version,
        })]),
    };

    public static void AddShop(StubWeb web)
    {
        web.AddPage(ShopPage, $$"""<script type="application/ld+json">{"@type":"Product","image":"/limited.png"}</script><p>EAN {{Ean}}</p>""");
        web.AddImage("https://northwind.example/limited.png", 500, 700);
    }

    public static void AddCoverDatabase(StubWeb web)
    {
        web.AddPage(DatabaseResults, """
            <a class="item" href="/games/details/78-sky-harbour-ii"><div><h3 b-1>Sky Harbour II</h3> <p b-1>Sony Playstation 2</p></div></a>
            <a class="item" href="/games/details/76-sky-harbour"><div><h3 b-1>Sky Harbour</h3> <p b-1>Nintendo GameCube</p></div></a>
            <a class="item" href="/games/details/77-sky-harbour"><div><h3 b-1>Sky Harbour</h3> <p b-1>Sony Playstation 2</p></div></a>
            """);
        web.AddPage(DatabasePage, PageWith(
            ("america.png", "Box - Front", "North America", 810, 1100),
            ("europe.png", "Box - Front", "Europe", 800, 1100),
            ("back.png", "Box - Back", "Europe", 805, 1100)));
        web.AddImage($"{Pictures}europe.png", 800, 1100);
        web.AddImage($"{Pictures}america.png", 810, 1100);
    }

    // The page carries its data as one flat list, in which a field holds the position of its value.
    private static string PageWith(params (string File, string Kind, string Region, int Width, int Height)[] pictures)
    {
        var data = new List<object> { new { images = 1 } };
        foreach (var picture in pictures)
        {
            var position = data.Count;
            data.Add(new
            {
                fullGameImageFileName = position + 1,
                imageTypeName = position + 2,
                regionName = position + 3,
                fullGameImageWidth = position + 4,
                fullGameImageHeight = position + 5,
            });
            data.AddRange([picture.File, picture.Kind, picture.Region, picture.Width, picture.Height]);
        }

        return $"""<title>Sky Harbour - Games Database</title><script type="application/json" id="__NUXT_DATA__">{JsonSerializer.Serialize(data)}</script>""";
    }

    private static JsonArray Stated(string value) => new(new JsonObject { ["value"] = value, ["sources"] = new JsonArray(1, 2) });
}
