using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Api.Pages;
using Api.Providers.OpenAi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Api.Tests.Support;

// The whole application in memory, with a real database file of its own. Only the provider and the web are replaced.
internal sealed class LookupApplication(string? directory = null, int maximumPerDay = 50) : WebApplicationFactory<Program>
{
    public const string Key = "stub-key";

    private readonly int _maximumPerDay = maximumPerDay;

    public string Directory { get; } = directory ?? System.IO.Directory.CreateTempSubdirectory("lookups-").FullName;

    public StubProvider Provider { get; } = new();

    public StubWeb Web { get; } = new();

    public async Task<HttpClient> CreateClientWithProviderAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/providers", new { name = "Stub", kind = "openAi", address = "https://provider.example/v1", model = "stub-1", key = Key });
        response.EnsureSuccessStatusCode();
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Data:Directory", Directory);
        builder.UseSetting("Lookups:MaximumPerDay", $"{_maximumPerDay}");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<ResponsesClient>().ConfigurePrimaryHttpMessageHandler(() => Provider);
            services.AddHttpClient<PublicWebClient>().ConfigurePrimaryHttpMessageHandler(() => Web);
        });
    }
}

internal static class LookupClientExtensions
{
    // Starts a lookup and waits until it is finished.
    public static async Task<JsonObject> LookUpAsync(this HttpClient client, object request, CancellationToken cancellationToken)
    {
        var response = await client.PostAsJsonAsync("/api/lookups", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var document = await response.ReadObjectAsync(cancellationToken);
        while (document["status"]!.GetValue<string>() is "queued" or "running")
        {
            await Task.Delay(20, cancellationToken);
            document = (await client.GetFromJsonAsync<JsonObject>($"/api/lookups/{document["id"]}", cancellationToken))!;
        }

        return document;
    }

    public static async Task<JsonObject> ReadObjectAsync(this HttpResponseMessage response, CancellationToken cancellationToken) =>
        (await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken))!;

    public static JsonObject Attribute(this JsonObject document, string key) =>
        document["attributes"]!.AsArray().Select(attribute => attribute!.AsObject()).Single(attribute => attribute["key"]!.GetValue<string>() == key);
}
