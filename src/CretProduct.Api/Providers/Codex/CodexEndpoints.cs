using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Api.Providers.Codex;

internal static class CodexEndpoints
{
    private const string Route = "/api/codex/login";

    public static void MapCodex(this IEndpointRouteBuilder routes)
    {
        if (routes.ServiceProvider.GetRequiredService<IOptions<CodexOptions>>().Value.Enabled)
        {
            routes.MapGet(Route, ReadAsync);
            routes.MapPost(Route, StartAsync);
        }
    }

    private static async Task<Ok<CodexLoginStatus>> ReadAsync(CodexLogin login, CancellationToken cancellationToken) =>
        TypedResults.Ok(await login.ReadAsync(cancellationToken));

    private static async Task<Ok<CodexLoginStatus>> StartAsync(CodexLogin login, CancellationToken cancellationToken) =>
        TypedResults.Ok(await login.StartAsync(cancellationToken));
}
