using System.Text.Json;
using System.Text.Json.Serialization;
using Api;
using Api.Data;
using Api.Lookups;
using Api.Pages;
using Api.Products;
using Api.Providers;
using Api.Providers.Codex;

if (args is [HealthCheckCommand.Name])
{
    return await HealthCheckCommand.RunAsync();
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<CorrectProduct>();
builder.Services.AddScoped<ChooseImage>();
builder.Services.AddData(builder.Configuration);
builder.Services.AddPages();
builder.Services.AddProviders();
builder.Services.AddLookups();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

// The page names its scripts by their content. A browser that keeps an old page would ask for scripts that are gone.
var files = new StaticFileOptions
{
    OnPrepareResponse = file => file.Context.Response.Headers.CacheControl =
        file.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
};
app.UseStaticFiles(files);
app.UseRateLimiter();
app.MapHealthChecks("/health");
app.MapOpenApi();
app.MapAbout();
app.MapLookups();
app.MapProducts();
app.MapProductTypes();
app.MapProviders();
app.MapCodex();
app.MapImages();
app.MapFallbackToFile("index.html", files);

await app.MigrateDatabaseAsync();
await app.RunAsync();
return 0;
