using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Api.Tests.Support;

namespace Api.Tests.Products;

public sealed class ChooseImageTests
{
    private const string OwnPicture = "https://collectors.example/front.png";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Choose_AnotherPictureOfTheProduct_PutsItFirstAlsoAfterLookingUpAgain()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var document = await LookUpGameAsync(application, client);
        var second = document["images"]![1]!["url"]!.GetValue<string>();

        // Act
        var chosen = await ChooseAsync(client, document, second);
        var again = await LookUpGameAsync(application, client);

        // Assert
        Assert.Equal(second, chosen["images"]![0]!["url"]!.GetValue<string>());
        Assert.True(chosen["images"]![0]!["chosen"]!.GetValue<bool>());
        Assert.Equal(2, chosen["images"]!.AsArray().Count);
        Assert.Equal(second, again["images"]![0]!["url"]!.GetValue<string>());
    }

    [Theory]
    [InlineData(OwnPicture)]
    [InlineData("https://collectors.example/my-copy")]
    public async Task Choose_AddressOfAPictureOrAPage_AddsThePicture(string address)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var document = await LookUpGameAsync(application, client);
        application.Web.AddImage(OwnPicture, 640, 900);
        application.Web.AddPage("https://collectors.example/my-copy", """<meta property="og:image" content="/front.png">""");

        // Act
        var chosen = await ChooseAsync(client, document, address);
        var products = await client.GetFromJsonAsync<JsonArray>("/api/products", Cancellation);
        using var response = await client.DeleteAsync(RouteOf(document), Cancellation);
        var undone = await response.ReadObjectAsync(Cancellation);

        // Assert
        var picture = chosen["images"]![0]!;
        Assert.Equal(640, picture["width"]!.GetValue<int>());
        Assert.Null(picture["source"]);
        Assert.Equal(3, chosen["images"]!.AsArray().Count);
        Assert.Equal(picture["url"]!.GetValue<string>(), products![0]!["imageUrl"]!.GetValue<string>());
        Assert.Equal(document["images"]!.ToJsonString(), undone["images"]!.ToJsonString());
    }

    [Theory]
    [InlineData("https://collectors.example/nothing")]
    [InlineData("http://10.1.2.3/front.png")]
    [InlineData("/api/images/00000000000000000000000000000000.png")]
    [InlineData("")]
    public async Task Choose_NoUsablePicture_IsRefused(string address)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var document = await LookUpGameAsync(application, client);

        // Act
        using var response = await client.PutAsJsonAsync(RouteOf(document), new { address }, Cancellation);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<JsonObject> LookUpGameAsync(LookupApplication application, HttpClient client)
    {
        SampleGame.AddShop(application.Web);
        SampleGame.AddCoverDatabase(application.Web);
        application.Provider.Answer(SampleGame.Answer(), SampleGame.AllPages);
        application.Provider.Answer(SampleGame.Looked(("front", "unclear"), ("box", "same")));
        return await client.LookUpAsync(new { query = SampleGame.Ean, type = "game", refresh = true }, Cancellation);
    }

    private static async Task<JsonObject> ChooseAsync(HttpClient client, JsonObject document, string address)
    {
        using var response = await client.PutAsJsonAsync(RouteOf(document), new { address }, Cancellation);
        response.EnsureSuccessStatusCode();
        return await response.ReadObjectAsync(Cancellation);
    }

    private static string RouteOf(JsonObject document) => $"/api/products/{document["product"]!["id"]}/image";
}
