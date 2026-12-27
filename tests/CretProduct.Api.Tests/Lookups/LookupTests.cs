using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Api.Products.Types;
using Api.Tests.Support;

namespace Api.Tests.Lookups;

public sealed class LookupTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LookUp_CodeSeenOnAPage_AnswersFoundWithEveryAttributeOfTheType()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);

        // Act
        var document = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Assert
        Assert.Equal("found", document["status"]!.GetValue<string>());
        Assert.Empty(document["doubts"]!.AsArray());
        Assert.Equal("CB17-512", document["product"]!["mpn"]!.GetValue<string>());
        Assert.Equal("Contoso Book 17", document["product"]!["name"]!.GetValue<string>());
        Assert.Equal(
            LaptopType.Definition.Attributes.Select(attribute => attribute.Key),
            document["attributes"]!.AsArray().Select(attribute => attribute!["key"]!.GetValue<string>()));
        Assert.Null(document.Attribute("brightness")["value"]);
        Assert.Null(document.Attribute("brightness")["certainty"]);
        Assert.Equal(2000, document["run"]!["usage"]!["inputTokens"]!.GetValue<int>());
        Assert.Equal(2, document["run"]!["usage"]!["searches"]!.GetValue<int>());
    }

    [Fact]
    public async Task LookUp_PagesContradictEachOther_KeepsTheMakerAndShowsTheOthers()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);

        // Act
        var document = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Assert
        var ports = document.Attribute("usbCPorts");
        Assert.Equal(1, ports["value"]!.GetValue<int>());
        Assert.Equal("disputed", ports["certainty"]!.GetValue<string>());
        Assert.Equal(2, ports["deviations"]![0]!["value"]!.GetValue<int>());
        var wifi = document.Attribute("wifi");
        Assert.Equal("Wi-Fi 5", wifi["value"]!.GetValue<string>());
        Assert.Equal("confirmed", wifi["certainty"]!.GetValue<string>());
        Assert.Equal("Wi-Fi 6E", wifi["deviations"]![0]!["value"]!.GetValue<string>());
        Assert.Equal(17.3m, document.Attribute("screenSize")["value"]!.GetValue<decimal>());
        Assert.Equal("inch", document.Attribute("screenSize")["unit"]!.GetValue<string>());
    }

    [Fact]
    public async Task LookUp_PagesReported_AreCheckedAndNamedForWhatTheyAre()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Web.AddImage("https://northwind.example/cb17.png", 800, 600);
        application.Web.AddPage(SampleAnswers.ShopPage, """<meta property="og:image" content="/cb17.png"><p>CB17-512, EAN 9520000123451</p>""");
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);
        var specified = SampleAnswers.Specify();
        specified["sources"]!.AsArray().Add(SampleAnswers.Source(4, "https://invented.example/cb17", "shop", SampleAnswers.PartNumber));
        application.Provider.Answer(specified, SampleAnswers.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Assert
        var sources = document["sources"]!.AsArray().Select(source => $"{source!["url"]} {source["kind"]} {source["code"]}");
        Assert.Equal(
            [$"{SampleAnswers.MakerPage} manufacturer reported", $"{SampleAnswers.ShopPage} shop seen", $"{SampleAnswers.DatabasePage} database reported"],
            sources);
        var image = Assert.Single(document["images"]!.AsArray())!;
        Assert.Equal(2, image["source"]!.GetValue<int>());
        using var picture = await client.GetAsync(image["url"]!.GetValue<string>(), Cancellation);
        Assert.Equal("image/png", picture.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task LookUp_BarcodeOnlyReportedByOneSite_IsUncertain()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Assert
        Assert.Equal("uncertain", document["status"]!.GetValue<string>());
        Assert.Equal("codeNotSeen", Assert.Single(document["doubts"]!.AsArray())!.GetValue<string>());
    }

    [Fact]
    public async Task LookUp_MostValuesFromOneSite_IsUncertain()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Web.AddPage(SampleAnswers.ShopPage, "<p>CB17-512, EAN 9520000123451</p>");
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.SpecifyFromOneShop(), SampleAnswers.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Assert
        Assert.Equal("uncertain", document["status"]!.GetValue<string>());
        Assert.Equal("oneSource", Assert.Single(document["doubts"]!.AsArray())!.GetValue<string>());
        Assert.Equal("single", document.Attribute("memory")["certainty"]!.GetValue<string>());
    }

    [Fact]
    public async Task LookUp_NameOfSeveralVersions_IsUncertain()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleAnswers.Identify(severalMatches: true), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = "Contoso Book 17" }, Cancellation);

        // Assert
        Assert.Equal("uncertain", document["status"]!.GetValue<string>());
        Assert.Equal("severalMatches", Assert.Single(document["doubts"]!.AsArray())!.GetValue<string>());
    }

    [Fact]
    public async Task LookUp_NothingFound_AnswersInTheSameForm()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        var found = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);
        application.Provider.Answer(SampleAnswers.NothingFound());

        // Act
        var document = await client.LookUpAsync(new { query = "Nonsense 1" }, Cancellation);

        // Assert
        Assert.Equal("notFound", document["status"]!.GetValue<string>());
        Assert.Null(document["product"]);
        Assert.Equal(found.Select(property => property.Key), document.Select(property => property.Key));
    }

    [Fact]
    public async Task LookUp_KnownCode_AnswersFromStorageWithoutAProvider()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Act
        using var response = await client.PostAsJsonAsync("/api/lookups", new { query = "cb17 512" }, Cancellation);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.ReadObjectAsync(Cancellation);
        Assert.True(document["fromStorage"]!.GetValue<bool>());
        Assert.Equal("found", document["status"]!.GetValue<string>());
        Assert.Equal(2, application.Provider.Calls.Count);
    }

    [Fact]
    public async Task LookUp_PartNumberWithoutItsCountryVersion_AnswersFromStorage()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleAnswers.Identify(partNumber: "CB17X#ABB"), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);
        await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Act
        var document = await client.LookUpAsync(new { query = "cb17x" }, Cancellation);

        // Assert
        Assert.True(document["fromStorage"]!.GetValue<bool>());
        Assert.Equal("CB17X#ABB", document["product"]!["mpn"]!.GetValue<string>());
    }

    [Fact]
    public async Task LookUp_KnownProductAsAnotherType_LooksItUpAgain()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        var laptop = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);
        PrepareLaptop(application);

        // Act
        var tablet = await client.LookUpAsync(new { query = SampleAnswers.Ean, type = "tablet" }, Cancellation);

        // Assert
        Assert.Equal(laptop["product"]!["id"]!.GetValue<string>(), tablet["product"]!["id"]!.GetValue<string>());
        Assert.Equal("tablet", tablet["product"]!["type"]!.GetValue<string>());
        Assert.Equal(4, application.Provider.Calls.Count);
    }

    [Fact]
    public async Task LookUp_PageWithAnotherKindOfAddress_IsLeftOut()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);
        var specified = SampleAnswers.Specify();
        specified["sources"]!.AsArray().Add(SampleAnswers.Source(4, "javascript:alert(1)", "shop", SampleAnswers.PartNumber));
        application.Provider.Answer(specified, [.. SampleAnswers.AllPages, "javascript:alert(1)"]);

        // Act
        var document = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Assert
        Assert.All(document["sources"]!.AsArray(), source => Assert.StartsWith("https://", source!["url"]!.GetValue<string>(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task LookUp_OtherCodeOfAKnownProduct_SavesTheSecondCall()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        var first = await client.LookUpAsync(new { query = SampleAnswers.PartNumber }, Cancellation);
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);

        // Act
        var second = await client.LookUpAsync(new { query = "Contoso Book 17 512 GB" }, Cancellation);

        // Assert
        Assert.Equal(first["product"]!["id"]!.GetValue<string>(), second["product"]!["id"]!.GetValue<string>());
        Assert.Equal(["identify", "specify", "identify"], application.Provider.Calls.Select(call => call.TaskName));
    }

    [Fact]
    public async Task LookUp_UnprovenBarcodeOfAKnownProduct_IsUncertain()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        var known = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = "9520000999995" }, Cancellation);
        var fromStorage = await client.LookUpAsync(new { query = "9520000999995" }, Cancellation);
        var product = await client.GetFromJsonAsync<JsonObject>($"/api/products/{known["product"]!["id"]}", Cancellation);

        // Assert
        Assert.Equal(known["product"]!["id"]!.GetValue<string>(), document["product"]!["id"]!.GetValue<string>());
        Assert.Equal("codeNotSeen", Assert.Single(document["doubts"]!.AsArray())!.GetValue<string>());
        Assert.Equal("uncertain", fromStorage["status"]!.GetValue<string>());
        Assert.Equal("found", product!["status"]!.GetValue<string>());
        Assert.Equal([SampleAnswers.Ean], product["product"]!["eans"]!.AsArray().Select(ean => ean!.GetValue<string>()));
    }

    [Fact]
    public async Task LookUp_ProvenBarcodeOfAKnownProduct_IsFoundAndKept()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        await client.LookUpAsync(new { query = SampleAnswers.PartNumber }, Cancellation);
        application.Web.AddPage("https://northwind.example/same-laptop", "<p>CB17-512, EAN 9520000999995</p>");
        var identified = SampleAnswers.Identify(eans: SampleAnswers.Ean);
        identified["sources"]!.AsArray().Add(SampleAnswers.Source(3, "https://northwind.example/same-laptop", "shop"));
        application.Provider.Answer(identified, SampleAnswers.AllPages);

        // Act
        var document = await client.LookUpAsync(new { query = "9520000999995" }, Cancellation);

        // Assert
        Assert.Equal("found", document["status"]!.GetValue<string>());
        Assert.Equal([SampleAnswers.Ean, "9520000999995"], document["product"]!["eans"]!.AsArray().Select(ean => ean!.GetValue<string>()));
        Assert.Equal(3, application.Provider.Calls.Count);
    }

    [Fact]
    public async Task LookUp_ExactCodeAfterAVagueName_IsNoLongerAmbiguous()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Web.AddPage(SampleAnswers.ShopPage, "<p>CB17-512, EAN 9520000123451</p>");
        application.Provider.Answer(SampleAnswers.Identify(severalMatches: true), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);
        var vague = await client.LookUpAsync(new { query = "Contoso Book 17" }, Cancellation);

        // Act
        var exact = await client.LookUpAsync(new { query = SampleAnswers.PartNumber }, Cancellation);

        // Assert
        Assert.Equal("uncertain", vague["status"]!.GetValue<string>());
        Assert.Equal("found", exact["status"]!.GetValue<string>());
        Assert.True(exact["fromStorage"]!.GetValue<bool>());
    }

    [Fact]
    public async Task LookUp_Again_KeepsTheCorrection()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        var first = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);
        using var correction = await client.PutAsJsonAsync($"/api/products/{first["product"]!["id"]}/corrections/memory", new { value = 32 }, Cancellation);
        correction.EnsureSuccessStatusCode();
        PrepareLaptop(application);

        // Act
        var document = await client.LookUpAsync(new { query = SampleAnswers.Ean, refresh = true }, Cancellation);

        // Assert
        Assert.Equal(4, application.Provider.Calls.Count);
        var memory = document.Attribute("memory");
        Assert.Equal(32, memory["value"]!.GetValue<int>());
        Assert.Equal("corrected", memory["certainty"]!.GetValue<string>());
        Assert.Equal(16, memory["deviations"]![0]!["value"]!.GetValue<int>());
    }

    [Fact]
    public async Task LookUp_AgainUnderAnotherPartNumber_StaysOneProduct()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(Identified("CB17-512", "9520000123451"), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);
        application.Provider.Answer(Identified("210-CB17", "9520000999995"), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);

        // Act
        await client.LookUpAsync(new { query = "Contoso Book 17" }, Cancellation);
        await client.LookUpAsync(new { query = "Contoso Book 17", refresh = true }, Cancellation);

        // Assert
        var product = Assert.Single((await client.GetFromJsonAsync<JsonArray>("/api/products", Cancellation))!);
        Assert.Equal("210-CB17", product!["mpn"]!.GetValue<string>());
        using var stored = await client.PostAsJsonAsync("/api/lookups", new { query = "CB17-512" }, Cancellation);
        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);

        static JsonObject Identified(string partNumber, string ean) => SampleAnswers.Identify(partNumber, eans: ean);
    }

    [Fact]
    public async Task LookUp_VagueNameAgain_LeavesTheOtherVersionAlone()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);
        application.Provider.Answer(SampleAnswers.Identify(severalMatches: true), SampleAnswers.AllPages);
        await client.LookUpAsync(new { query = "Contoso Book 17" }, Cancellation);
        application.Provider.Answer(SampleAnswers.Identify("CB17-1024", severalMatches: true, "9520000999995"), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);

        // Act
        await client.LookUpAsync(new { query = "Contoso Book 17", refresh = true }, Cancellation);

        // Assert
        var products = (await client.GetFromJsonAsync<JsonArray>("/api/products", Cancellation))!;
        Assert.Equal(["CB17-1024", "CB17-512"], products.Select(product => product!["mpn"]!.GetValue<string>()).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task LookUp_AgainWithAFailingProvider_KeepsWhatIsStored()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        var first = await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);
        application.Provider.Refuse(HttpStatusCode.TooManyRequests, """{"error":{"code":"insufficient_quota","message":"No credit."}}""");

        // Act
        var failed = await client.LookUpAsync(new { query = SampleAnswers.Ean, refresh = true }, Cancellation);

        // Assert
        Assert.Equal("failed", failed["status"]!.GetValue<string>());
        Assert.Equal("The credit of this key is used up.", failed["error"]!.GetValue<string>());
        var stored = await client.GetFromJsonAsync<JsonObject>($"/api/products/{first["product"]!["id"]}", Cancellation);
        Assert.Equal("found", stored!["status"]!.GetValue<string>());
    }

    [Fact]
    public async Task Start_WhileTheProviderWorks_AnswersAtOnceAndShowsProgress()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var signal = new TaskCompletionSource();
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);
        application.Provider.AnswerWhen(signal.Task, SampleAnswers.Specify(), SampleAnswers.AllPages);

        // Act
        using var response = await client.PostAsJsonAsync("/api/lookups", new { query = SampleAnswers.Ean }, Cancellation);
        using var repeated = await client.PostAsJsonAsync("/api/lookups", new { query = SampleAnswers.Ean }, Cancellation);
        var started = await response.ReadObjectAsync(Cancellation);
        var running = started;
        while (running["progress"]?["step"]?.GetValue<string>() != "specify")
        {
            await Task.Delay(20, Cancellation);
            running = (await client.GetFromJsonAsync<JsonObject>(response.Headers.Location, Cancellation))!;
        }

        signal.SetResult();

        // Assert
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(started["id"]!.GetValue<string>(), (await repeated.ReadObjectAsync(Cancellation))["id"]!.GetValue<string>());
        Assert.Equal("running", running["status"]!.GetValue<string>());
        Assert.Equal(1, running["progress"]!["searches"]!.GetValue<int>());
    }

    [Fact]
    public async Task Start_AfterTheDailyMaximum_IsRefusedButStorageStillAnswers()
    {
        // Arrange
        await using var application = new LookupApplication(maximumPerDay: 1);
        using var client = await application.CreateClientWithProviderAsync();
        PrepareLaptop(application);
        await client.LookUpAsync(new { query = SampleAnswers.Ean }, Cancellation);

        // Act
        using var refused = await client.PostAsJsonAsync("/api/lookups", new { query = "Contoso Book 14" }, Cancellation);
        using var stored = await client.PostAsJsonAsync("/api/lookups", new { query = SampleAnswers.Ean }, Cancellation);

        // Assert
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
        Assert.Equal(2, application.Provider.Calls.Count);
    }

    [Theory]
    [InlineData("""{"query":"9520000123456"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"query":" "}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"query":"CB17-512","type":"spaceship"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"query":"CB17-512"}""", HttpStatusCode.Conflict)]
    public async Task Start_CannotBeAsked_IsRefused(string body, HttpStatusCode expected)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = application.CreateClient();
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        // Act
        using var response = await client.PostAsync("/api/lookups", content, Cancellation);

        // Assert
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Restart_DuringALookup_ClosesItAsFailed()
    {
        // Arrange
        var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.AnswerWhen(Task.Delay(Timeout.Infinite, Cancellation), SampleAnswers.Identify());
        using var response = await client.PostAsJsonAsync("/api/lookups", new { query = SampleAnswers.Ean }, Cancellation);
        await application.DisposeAsync();

        // Act
        await using var restarted = new LookupApplication(application.Directory);
        var document = await restarted.CreateClient().GetFromJsonAsync<JsonObject>(response.Headers.Location, Cancellation);

        // Assert
        Assert.Equal("failed", document!["status"]!.GetValue<string>());
        Assert.Equal("The service stopped during this lookup. Start it again.", document["error"]!.GetValue<string>());
    }

    // The shop's page can be opened and shows both codes.
    private static void PrepareLaptop(LookupApplication application)
    {
        application.Web.AddPage(SampleAnswers.ShopPage, "<p>CB17-512, EAN 9520000123451</p>");
        application.Provider.Answer(SampleAnswers.Identify(), SampleAnswers.AllPages);
        application.Provider.Answer(SampleAnswers.Specify(), SampleAnswers.AllPages);
    }
}
