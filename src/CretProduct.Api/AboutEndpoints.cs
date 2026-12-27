using System.Reflection;
using Api.Data;
using Api.Lookups;
using Api.Providers;
using Api.Providers.Codex;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Api;

internal sealed record AboutResponse
{
    public required string Name { get; init; }

    public required string Version { get; init; }

    public required int LookupsToday { get; init; }

    public required int MaximumPerDay { get; init; }

    public required IReadOnlyList<ProviderKind> ProviderKinds { get; init; }
}

internal static class AboutEndpoints
{
    private static readonly Assembly Application = typeof(AboutEndpoints).Assembly;

    public static void MapAbout(this IEndpointRouteBuilder routes) => routes.MapGet("/api/about", ReadAsync);

    private static async Task<Ok<AboutResponse>> ReadAsync(
        LookupDbContext database,
        TimeProvider time,
        IOptions<LookupOptions> lookups,
        IOptions<CodexOptions> codex,
        CancellationToken cancellationToken) => TypedResults.Ok(new AboutResponse
        {
            Name = Application.GetCustomAttribute<AssemblyProductAttribute>()!.Product,
            Version = Application.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion,
            LookupsToday = await database.Lookups.CountPaidSinceAsync(time.GetUtcNow().AddDays(-1), cancellationToken),
            MaximumPerDay = lookups.Value.MaximumPerDay,
            ProviderKinds = [.. Enum.GetValues<ProviderKind>().Where(kind => kind != ProviderKind.Codex || codex.Value.Enabled)],
        });
}
