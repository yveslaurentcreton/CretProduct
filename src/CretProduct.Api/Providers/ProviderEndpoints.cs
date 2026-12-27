using Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Api.Providers;

// Without the key: HasKey only says that there is one.
internal sealed record ProviderItem
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required ProviderKind Kind { get; init; }

    public required string? Address { get; init; }

    public required string Model { get; init; }

    public required ProviderEffort Effort { get; init; }

    public required bool IsFast { get; init; }

    public required bool HasKey { get; init; }

    public required bool IsDefault { get; init; }
}

// Key: null leaves the stored key as it is.
internal sealed record ProviderBody
{
    public string? Name { get; init; }

    public required ProviderKind Kind { get; init; }

    public string? Address { get; init; }

    public string? Model { get; init; }

    public ProviderEffort Effort { get; init; }

    public bool IsFast { get; init; }

    public string? Key { get; init; }
}

internal sealed record DefaultProviderBody(Guid Id);

internal static class ProviderEndpoints
{
    public const string TestLimit = "ProviderTest";

    private const string Route = "/api/providers";
    private const int MaximumLength = 200;

    public static void MapProviders(this IEndpointRouteBuilder routes)
    {
        routes.MapGet(Route, ListAsync);
        routes.MapPost(Route, AddAsync);
        routes.MapPut(Route + "/{id:guid}", ChangeAsync);
        routes.MapDelete(Route + "/{id:guid}", RemoveAsync);
        routes.MapPut(Route + "/default", SetDefaultAsync);
        routes.MapPost(Route + "/{id:guid}/test", TestAsync).RequireRateLimiting(TestLimit);
    }

    private static async Task<Ok<List<ProviderItem>>> ListAsync(LookupDbContext database, CancellationToken cancellationToken)
    {
        var providers = await database.Providers.AsNoTracking().OrderBy(provider => provider.CreatedAt).ToListAsync(cancellationToken);
        return TypedResults.Ok(providers.ConvertAll(ToItem));
    }

    private static async Task<Results<Created<ProviderItem>, ValidationProblem>> AddAsync(ProviderBody body, ManageProviders manage, CancellationToken cancellationToken)
    {
        if (ErrorsIn(body) is { Count: > 0 } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var provider = await manage.AddAsync(ToSettings(body), cancellationToken);
        return TypedResults.Created($"{Route}/{provider.Id}", ToItem(provider));
    }

    private static async Task<Results<Ok<ProviderItem>, NotFound, ValidationProblem>> ChangeAsync(Guid id, ProviderBody body, ManageProviders manage, CancellationToken cancellationToken)
    {
        if (ErrorsIn(body) is { Count: > 0 } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return await manage.ChangeAsync(id, ToSettings(body), cancellationToken) is { } provider ? TypedResults.Ok(ToItem(provider)) : TypedResults.NotFound();
    }

    private static async Task<Results<NoContent, NotFound>> RemoveAsync(Guid id, ManageProviders manage, CancellationToken cancellationToken) =>
        await manage.RemoveAsync(id, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound();

    private static async Task<Results<NoContent, NotFound>> SetDefaultAsync(DefaultProviderBody body, ManageProviders manage, CancellationToken cancellationToken) =>
        await manage.SetDefaultAsync(body.Id, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound();

    private static async Task<Results<Ok<ProviderTestResult>, NotFound>> TestAsync(Guid id, TestProvider testProvider, CancellationToken cancellationToken) =>
        await testProvider.ExecuteAsync(id, cancellationToken) is { } result ? TypedResults.Ok(result) : TypedResults.NotFound();

    private static Dictionary<string, string[]> ErrorsIn(ProviderBody body)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(body.Name) || body.Name.Length > MaximumLength)
        {
            errors["name"] = ["Give the provider a name."];
        }

        if (string.IsNullOrWhiteSpace(body.Model) || body.Model.Length > MaximumLength)
        {
            errors["model"] = ["Give the name of a model."];
        }

        if (!string.IsNullOrWhiteSpace(body.Address) && !IsWebAddress(body.Address))
        {
            errors["address"] = ["Give a full address, such as https://api.example.com/v1."];
        }

        return errors;
    }

    private static bool IsWebAddress(string address) =>
        Uri.TryCreate(address.Trim(), UriKind.Absolute, out var url) && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp);

    private static ProviderSettings ToSettings(ProviderBody body) => new()
    {
        Name = body.Name!.Trim(),
        Kind = body.Kind,
        Address = body.Kind != ProviderKind.OpenAi || string.IsNullOrWhiteSpace(body.Address) ? null : body.Address.Trim().TrimEnd('/'),
        Model = body.Model!.Trim(),
        Effort = body.Effort,
        IsFast = body.Kind != ProviderKind.Claude && body.IsFast,
        NewKey = string.IsNullOrWhiteSpace(body.Key) ? null : body.Key.Trim(),
    };

    private static ProviderItem ToItem(Provider provider)
    {
        return new ProviderItem
        {
            Id = provider.Id,
            Name = provider.Name,
            Kind = provider.Kind,
            Address = provider.Address,
            Model = provider.Model,
            Effort = provider.Effort,
            IsFast = provider.IsFast,
            HasKey = provider.ProtectedKey is not null,
            IsDefault = provider.IsDefault,
        };
    }
}
