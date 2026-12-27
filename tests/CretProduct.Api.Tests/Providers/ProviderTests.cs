using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using Api.Tests.Support;

namespace Api.Tests.Providers;

public sealed class ProviderTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Providers_WithAKey_NeverReturnIt()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();

        // Act
        var list = await client.GetStringAsync("/api/providers", Cancellation);
        var stored = await ReadOpenFileAsync(application, "lookups.db") + await ReadOpenFileAsync(application, "lookups.db-wal");

        // Assert
        Assert.Contains("\"hasKey\":true", list, StringComparison.Ordinal);
        Assert.DoesNotContain(LookupApplication.Key, list, StringComparison.Ordinal);
        Assert.Contains("https://provider.example/v1", stored, StringComparison.Ordinal);
        Assert.DoesNotContain(LookupApplication.Key, stored, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://provider.example/v1", "Renamed", true)]
    [InlineData("https://elsewhere.example/v1", "Stub", false)]
    public async Task Change_WithoutANewKey_KeepsTheKeyOnlyForTheSameAddress(string address, string name, bool expected)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var id = (await client.GetFromJsonAsync<JsonArray>("/api/providers", Cancellation))![0]!["id"];

        // Act
        using var response = await client.PutAsJsonAsync($"/api/providers/{id}", new { name, kind = "openAi", address, model = "stub-2" }, Cancellation);

        // Assert
        Assert.Equal(expected, (await response.ReadObjectAsync(Cancellation))["hasKey"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Default_FirstProviderAndTheOneChosenLater()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        using var added = await client.PostAsJsonAsync("/api/providers", new { name = "Second", kind = "openAi", model = "stub-2" }, Cancellation);
        var second = await added.ReadObjectAsync(Cancellation);

        // Act
        using var chosen = await client.PutAsJsonAsync("/api/providers/default", new { id = second["id"]!.GetValue<string>() }, Cancellation);
        var providers = await client.GetFromJsonAsync<JsonArray>("/api/providers", Cancellation);

        // Assert
        Assert.False(second["isDefault"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.NoContent, chosen.StatusCode);
        Assert.Equal([false, true], providers!.Select(provider => provider!["isDefault"]!.GetValue<bool>()));
    }

    [Fact]
    public async Task Test_ProviderThatSearches_Succeeds()
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Answer(new JsonObject { ["organisation"] = "Sample", ["address"] = "https://standards.example" });

        // Act
        var result = await TestAsync(client);

        // Assert
        Assert.True(result["succeeded"]!.GetValue<bool>());
        var call = Assert.Single(application.Provider.Calls);
        Assert.Equal("https://provider.example/v1/responses", call.Address.AbsoluteUri);
        Assert.Equal(LookupApplication.Key, call.Key);
        Assert.Equal("web_search", call.Body["tools"]![0]!["type"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("openAi", true, "priority")]
    [InlineData("openAi", false, null)]
    [InlineData("claude", true, null)]
    public async Task Change_ToTheFasterService_IsAskedForWhereItExists(string kind, bool isFast, string? expected)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        var id = (await client.GetFromJsonAsync<JsonArray>("/api/providers", Cancellation))![0]!["id"]!.GetValue<string>();
        application.Provider.Answer(new JsonObject { ["organisation"] = "Sample", ["address"] = "https://standards.example" });

        // Act
        using var changed = await client.PutAsJsonAsync($"/api/providers/{id}", new { name = "Stub", kind, address = "https://provider.example/v1", model = "stub-1", isFast }, Cancellation);
        var provider = await changed.ReadObjectAsync(Cancellation);
        if (kind == "openAi")
        {
            await TestAsync(client);
        }

        // Assert
        Assert.Equal(expected is not null, provider["isFast"]!.GetValue<bool>());
        Assert.Equal(expected, application.Provider.Calls.SingleOrDefault()?.Body["service_tier"]?.GetValue<string>());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"Incorrect API key provided: sk-test"}}""", "The provider refused the key.")]
    [InlineData(HttpStatusCode.NotFound, """{"error":{"message":"No such model."}}""", "The provider does not know this model or address. No such model.")]
    [InlineData(HttpStatusCode.BadGateway, "<html>", "The provider answered with HTTP 502. ")]
    public async Task Test_ProviderThatRefuses_SaysWhy(HttpStatusCode status, string body, string expected)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = await application.CreateClientWithProviderAsync();
        application.Provider.Refuse(status, body);

        // Act
        var result = await TestAsync(client);

        // Assert
        Assert.False(result["succeeded"]!.GetValue<bool>());
        Assert.Equal(expected, result["error"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("""{"kind":"openAi","model":"stub-1"}""", "name")]
    [InlineData("""{"kind":"openAi","name":"Stub"}""", "model")]
    [InlineData("""{"kind":"openAi","name":"Stub","model":"stub-1","address":"provider"}""", "address")]
    public async Task Add_IncompleteProvider_NamesTheField(string body, string field)
    {
        // Arrange
        await using var application = new LookupApplication();
        using var client = application.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        using var response = await client.PostAsync("/api/providers", content, Cancellation);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.ReadObjectAsync(Cancellation))["errors"]!.AsObject().ContainsKey(field));
    }

    // The service has the file open. Windows lets others read it only when they allow the writing.
    private static async Task<string> ReadOpenFileAsync(LookupApplication application, string name)
    {
        await using var file = new FileStream(Path.Combine(application.Directory, name), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file, Encoding.Latin1);
        return await reader.ReadToEndAsync(Cancellation);
    }

    private static async Task<JsonObject> TestAsync(HttpClient client)
    {
        var id = (await client.GetFromJsonAsync<JsonArray>("/api/providers", Cancellation))![0]!["id"];
        using var response = await client.PostAsync($"/api/providers/{id}/test", content: null, Cancellation);
        return await response.ReadObjectAsync(Cancellation);
    }
}
