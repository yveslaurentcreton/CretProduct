using System.Net;
using System.Text.Json.Nodes;
using Api.Products.Types;
using Api.Tests.Support;

namespace Api.Tests.Lookups;

// Films, albums and books: like video games, but without a database for their covers.
public sealed class CollectibleTests
{
    private const string Ean = SampleGame.Ean;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("film", "Low Tide (DVD)", "a film or series on disc or tape")]
    [InlineData("music", "Low Tide (Robin Sample)", "an album or single")]
    [InlineData("book", "Low Tide (Alex Example)", "a book")]
    public async Task LookUp_WithTheProductType_AsksOneQuestionAndLooksAtTheCover(string type, string name, string subject)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        SampleGame.AddShop(application.Web);
        application.Provider.Answer(Answer(type), SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Looked(("front", "same")));

        // Act
        var document = await client.LookUpAsync(new { query = Ean, type }, Cancellation);

        // Assert
        Assert.Equal("found", document["status"]!.GetValue<string>());
        Assert.Equal(name, document["product"]!["name"]!.GetValue<string>());
        Assert.Equal("same", Assert.Single(document["images"]!.AsArray())!["version"]!.GetValue<string>());
        Assert.Equal(["answer", "look"], application.Provider.Calls.Select(call => call.TaskName));
        Assert.DoesNotContain("coverPages", application.Provider.Calls.First().Body.ToJsonString(), StringComparison.Ordinal);
        Assert.Contains(subject, application.Provider.Calls.Last().Body.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task LookUp_PagesNameTheLanguagesInAnotherOrder_AreInAgreement()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var answer = Answer("film");
        answer["attributes"]!["subtitles"] = new JsonArray(Reading("Dutch, French", 1), Reading("French, Dutch", 2));
        application.Provider.Answer(answer, SampleGame.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = Ean, type = "film" }, Cancellation);

        // Assert
        var subtitles = document.Attribute("subtitles");
        Assert.Equal("Dutch, French", subtitles["value"]!.GetValue<string>());
        Assert.Equal("confirmed", subtitles["certainty"]!.GetValue<string>());
    }

    // The same code may stand on versions in several languages for a game, but not for these.
    [Fact]
    public async Task LookUp_ABarcodeThatSeemsToFitSeveralVersions_IsNotInDoubt()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var answer = Answer("music");
        answer["severalMatches"] = true;
        application.Provider.Answer(answer, SampleGame.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = Ean, type = "music" }, Cancellation);

        // Assert
        Assert.Empty(document["doubts"]!.AsArray());
    }

    [Fact]
    public async Task LookUp_ATitleInSeveralFormats_ListsThem()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Web.AddPage(SampleGame.ShopPage, $"<p>EAN {Ean}</p>");
        var answer = Answer("film");
        answer["severalMatches"] = true;
        answer["versions"] = new JsonArray(Version("DVD", Ean), Version("Blu-ray", "9520000999995"));
        application.Provider.Answer(answer, SampleGame.AllPages);
        application.Provider.Refuse(HttpStatusCode.BadRequest, """{"error":{"message":"This model does not take pictures."}}""");

        // Act
        var document = await client.LookUpAsync(new { query = "Low Tide", type = "film" }, Cancellation);

        // Assert
        Assert.Contains("severalMatches", document["doubts"]!.AsArray().Select(doubt => doubt!.GetValue<string>()));
        Assert.Equal([Ean, "9520000999995"], document["versions"]!.AsArray().Select(version => version!["query"]!.GetValue<string>()));
    }

    private static JsonObject Answer(string type)
    {
        var answer = SampleGame.Answer(partNumber: "");
        answer.Remove("coverPages");
        answer["product"]!["model"] = "Low Tide";
        var values = new Dictionary<string, string> { ["medium"] = "DVD", ["binding"] = "Paperback", ["artist"] = "Robin Sample", ["author"] = "Alex Example", ["releaseDate"] = "2003-05-02", ["edition"] = "Standard" };
        if (type == "music")
        {
            values["medium"] = "CD";
        }

        answer["attributes"] = new JsonObject(ProductTypes.Find(type)!.Attributes.Select(attribute =>
            KeyValuePair.Create(attribute.Key, (JsonNode?)(values.TryGetValue(attribute.Key, out var value) ? new JsonArray(Reading(value, 1, 2)) : []))));
        return answer;
    }

    private static JsonObject Reading(string value, params int[] sources) => new() { ["value"] = value, ["sources"] = new JsonArray([.. sources.Select(source => JsonValue.Create(source))]) };

    private static JsonObject Version(string name, string ean) => new() { ["name"] = name, ["partNumber"] = "", ["ean"] = ean };
}
