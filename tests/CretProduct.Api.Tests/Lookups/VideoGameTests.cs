using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Api.Tests.Support;

namespace Api.Tests.Lookups;

public sealed class VideoGameTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LookUp_WithTheProductType_AsksOneQuestion()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        SampleGame.AddShop(application.Web);
        application.Provider.Answer(SampleGame.Answer(), SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Looked(("box", "same")));

        // Act
        var document = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        Assert.Equal("found", document["status"]!.GetValue<string>());
        Assert.Equal("Sky Harbour (PlayStation 2)", document["product"]!["name"]!.GetValue<string>());
        Assert.Equal("Sky Harbour", document["product"]!["model"]!.GetValue<string>());
        Assert.Equal("confirmed", document.Attribute("releaseDate")["certainty"]!.GetValue<string>());
        Assert.Equal(["answer", "look"], application.Provider.Calls.Select(call => call.TaskName));
        Assert.Contains("\"coverPages\"", application.Provider.Calls.First().Body.ToJsonString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task LookUp_WithoutTheProductType_AsksTheAttributesAfterwards()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var answer = SampleGame.Answer();
        var identified = answer.DeepClone().AsObject();
        identified.Remove("attributes");
        identified["product"]!["type"] = "game";
        identified.Remove("coverPages");
        SampleGame.AddCoverDatabase(application.Web);
        application.Provider.Answer(identified, SampleGame.AllPages);
        application.Provider.Answer(new JsonObject { ["coverPages"] = new JsonArray(SampleGame.DatabasePage), ["sources"] = answer["sources"]!.DeepClone(), ["attributes"] = answer["attributes"]!.DeepClone() }, SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Looked(("front", "same")));

        // Act
        var document = await client.LookUpAsync(new { query = SampleGame.Ean }, Cancellation);

        // Assert
        Assert.Equal("Sky Harbour (PlayStation 2)", document["product"]!["name"]!.GetValue<string>());
        Assert.Single(document["images"]!.AsArray());
        Assert.Equal(["identify", "specify", "look"], application.Provider.Calls.Select(call => call.TaskName));
    }

    [Fact]
    public async Task LookUp_SeveralCovers_PutsTheOneOfThisVersionFirst()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        SampleGame.AddShop(application.Web);
        SampleGame.AddCoverDatabase(application.Web);
        application.Provider.Answer(SampleGame.Answer(), SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Looked(("front", "different"), ("box", "same")));

        // Act
        var document = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        var sources = document["sources"]!.AsArray().ToDictionary(source => source!["id"]!.GetValue<int>(), source => source!["url"]!.GetValue<string>());
        Assert.Equal(
            [$"500 same {SampleGame.ShopPage}", $"800 different {SampleGame.DatabasePage}"],
            document["images"]!.AsArray().Select(image => $"{image!["width"]} {image["version"]} {sources[image["source"]!.GetValue<int>()]}"));
        var look = application.Provider.Calls.Last().Body;
        Assert.Null(look["tools"]);
        Assert.Equal(["input_text", "input_image", "input_image"], look["input"]![0]!["content"]!.AsArray().Select(part => part!["type"]!.GetValue<string>()));
        Assert.StartsWith("data:image/png;base64,", look["input"]![0]!["content"]![1]!["image_url"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task LookUp_ProviderThatCannotLook_KeepsTheCoversAsFound()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        SampleGame.AddShop(application.Web);
        SampleGame.AddCoverDatabase(application.Web);
        application.Provider.Answer(SampleGame.Answer(), SampleGame.AllPages);
        application.Provider.Refuse(HttpStatusCode.BadRequest, """{"error":{"message":"This model does not take pictures."}}""");

        // Act
        var document = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        Assert.Equal("found", document["status"]!.GetValue<string>());
        Assert.Equal([800, 500], document["images"]!.AsArray().Select(image => image!["width"]!.GetValue<int>()));
        Assert.Null(document["images"]![0]!["version"]);
    }

    // The page does not know the asked title. Only someone who looks can tell whether it is the asked game.
    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 1)]
    public async Task LookUp_CoversUnderAnotherName_CountOnlyWhenLookedAt(bool canLook, int expected)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        SampleGame.AddShop(application.Web);
        SampleGame.AddCoverDatabase(application.Web, name: "Cloud Haven");
        application.Provider.Answer(SampleGame.Answer(), SampleGame.AllPages);
        if (canLook)
        {
            application.Provider.Answer(SampleGame.Looked(("front", "same"), ("box", "same")));
        }
        else
        {
            application.Provider.Refuse(HttpStatusCode.BadRequest, """{"error":{"message":"This model does not take pictures."}}""");
        }

        // Act
        var document = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        Assert.Equal(expected, document["images"]!.AsArray().Count);
        Assert.Equal(canLook, document["sources"]!.AsArray().Any(source => source!["url"]!.GetValue<string>() == SampleGame.DatabasePage));
    }

    [Fact]
    public async Task LookUp_WhileTheCoverIsChosen_ShowsTheRestAlready()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        SampleGame.AddShop(application.Web);
        var signal = new TaskCompletionSource();
        application.Provider.Answer(SampleGame.Answer(), SampleGame.AllPages);
        application.Provider.AnswerWhen(signal.Task, SampleGame.Looked(("front", "same")));
        using var response = await client.PostAsJsonAsync("/api/lookups", new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Act
        var document = await response.ReadObjectAsync(Cancellation);
        while (document["product"] is null)
        {
            await Task.Delay(20, Cancellation);
            document = (await client.GetFromJsonAsync<JsonObject>(response.Headers.Location, Cancellation))!;
        }

        signal.SetResult();

        // Assert
        Assert.Equal("running", document["status"]!.GetValue<string>());
        Assert.Equal("PAL", document.Attribute("region")["value"]!.GetValue<string>());
        Assert.Empty(document["images"]!.AsArray());
    }

    [Fact]
    public async Task LookUp_BarcodeOfSeveralVersions_IsUncertain()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleGame.Answer(severalMatches: true), SampleGame.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        Assert.Equal("severalMatches", Assert.Single(document["doubts"]!.AsArray())!.GetValue<string>());
    }

    [Fact]
    public async Task LookUp_BarcodeOfSeveralVersions_ListsThemToChooseFrom()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleGame.Answer("SLES-99001", severalMatches: true, ("English", "SLES-99001"), ("Italian", "SLES-99008"), ("French", "")), SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Answer("SLES-99008"), SampleGame.AllPages);

        // Act
        var before = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);
        var chosen = await client.LookUpAsync(new { query = QueriesOf(before)[1], type = "game" }, Cancellation);
        var after = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        Assert.Equal(["SLES-99001", "SLES-99008", "Sky Harbour French"], QueriesOf(before));
        Assert.Equal([IdOf(before), null, null], ProductsOf(before));
        Assert.Empty(chosen["versions"]!.AsArray());
        Assert.Equal("SLES-99008", chosen["product"]!["mpn"]!.GetValue<string>());
        Assert.Equal([IdOf(before), IdOf(chosen), null], ProductsOf(after));
        Assert.Equal("uncertain", after["status"]!.GetValue<string>());

        static string[] QueriesOf(JsonObject document) => [.. document["versions"]!.AsArray().Select(version => version!["query"]!.GetValue<string>())];
        static string?[] ProductsOf(JsonObject document) => [.. document["versions"]!.AsArray().Select(version => version!["productId"]?.GetValue<string>())];
    }

    [Fact]
    public async Task LookUp_ClearQuestion_HasNoVersionsToChooseFrom()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleGame.Answer(severalMatches: false, versions: ("English", "SLES-99001")), SampleGame.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        Assert.Empty(document["versions"]!.AsArray());
    }

    // Two versions with one barcode, each with its own code on the disc.
    [Fact]
    public async Task LookUp_CodeOfAnotherVersion_IsAnotherProductAndLeavesTheBarcode()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleGame.Answer("SLES-99001"), SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Answer("SLES-99008"), SampleGame.AllPages);

        // Act
        var english = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);
        var italian = await client.LookUpAsync(new { query = "SLES 99008", type = "game" }, Cancellation);
        var stored = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);

        // Assert
        Assert.Equal("SLES-99008", italian["product"]!["mpn"]!.GetValue<string>());
        Assert.NotEqual(IdOf(english), IdOf(italian));
        Assert.Equal(IdOf(english), IdOf(stored));
        Assert.True(stored["fromStorage"]!.GetValue<bool>());
    }

    [Fact]
    public async Task LookUp_CodeOfAProductWithoutOne_CompletesThatProduct()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleGame.Answer(partNumber: "", severalMatches: true), SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Answer("SLES-99008"), SampleGame.AllPages);

        // Act
        var unknown = await client.LookUpAsync(new { query = SampleGame.Ean, type = "game" }, Cancellation);
        var known = await client.LookUpAsync(new { query = "SLES-99008", type = "game" }, Cancellation);

        // Assert
        Assert.Null(unknown["product"]!["mpn"]);
        Assert.Equal(IdOf(unknown), IdOf(known));
        Assert.Equal("SLES-99008", known["product"]!["mpn"]!.GetValue<string>());
        Assert.Equal("found", known["status"]!.GetValue<string>());
    }

    private static string IdOf(JsonObject document) => document["product"]!["id"]!.GetValue<string>();
}
