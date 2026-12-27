using System.Text.Json;
using Api.Data;
using Api.Lookups;
using Api.Lookups.Documents;
using Api.Lookups.Evidence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Api.Products;

internal sealed record ProductListItem
{
    public required Guid Id { get; init; }

    public required string Type { get; init; }

    public required string Name { get; init; }

    public required string Brand { get; init; }

    public required string? Mpn { get; init; }

    public required IReadOnlyList<string> Eans { get; init; }

    public required LookupStatus Status { get; init; }

    public required string? ImageUrl { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }
}

internal sealed record CorrectionBody(JsonElement Value);

// Address: one of the pictures of the product, or a picture or page on the web.
internal sealed record ChooseImageBody(string? Address);

internal static class ProductEndpoints
{
    private const string Route = "/api/products";
    private const int MaximumListed = 200;

    public static void MapProducts(this IEndpointRouteBuilder routes)
    {
        routes.MapGet(Route, ListAsync);
        routes.MapGet(Route + "/{id:guid}", ReadAsync);
        routes.MapPut(Route + "/{id:guid}/corrections/{key}", CorrectAsync);
        routes.MapDelete(Route + "/{id:guid}/corrections/{key}", RemoveCorrectionAsync);
        routes.MapPut(Route + "/{id:guid}/image", ChooseImageAsync);
        routes.MapDelete(Route + "/{id:guid}/image", RemoveChosenImageAsync);
    }

    private static async Task<Ok<IReadOnlyList<ProductListItem>>> ListAsync(LookupDbContext database, CancellationToken cancellationToken)
    {
        var products = await database.Products.AsNoTracking()
            .OrderByDescending(product => product.UpdatedAt)
            .Take(MaximumListed)
            .ToListAsync(cancellationToken);
        return TypedResults.Ok<IReadOnlyList<ProductListItem>>([.. products.Select(ToListItem)]);
    }

    private static async Task<Results<Ok<LookupDocument>, NotFound>> ReadAsync(Guid id, LookupDocuments documents, CancellationToken cancellationToken) =>
        await documents.FindForProductAsync(id, cancellationToken) is { } document ? TypedResults.Ok(document) : TypedResults.NotFound();

    private static async Task<Results<Ok<LookupDocument>, NotFound, ValidationProblem>> CorrectAsync(
        Guid id,
        string key,
        CorrectionBody body,
        CorrectProduct correctProduct,
        LookupDocuments documents,
        CancellationToken cancellationToken) => await correctProduct.ExecuteAsync(id, key, body.Value, cancellationToken) switch
        {
            CorrectProductOutcome.Corrected => TypedResults.Ok(await documents.FindForProductAsync(id, cancellationToken)),
            CorrectProductOutcome.NotAValue => TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["value"] = ["This is not a value of this attribute."] }),
            _ => TypedResults.NotFound(),
        };

    private static async Task<Results<Ok<LookupDocument>, NotFound>> RemoveCorrectionAsync(
        Guid id,
        string key,
        CorrectProduct correctProduct,
        LookupDocuments documents,
        CancellationToken cancellationToken) =>
        await correctProduct.UndoAsync(id, key, cancellationToken) ? TypedResults.Ok(await documents.FindForProductAsync(id, cancellationToken)) : TypedResults.NotFound();

    private static async Task<Results<Ok<LookupDocument>, NotFound, ValidationProblem>> ChooseImageAsync(
        Guid id,
        ChooseImageBody body,
        ChooseImage chooseImage,
        LookupDocuments documents,
        CancellationToken cancellationToken) => await chooseImage.ExecuteAsync(id, body.Address ?? "", cancellationToken) switch
        {
            ChooseImageOutcome.Chosen => TypedResults.Ok(await documents.FindForProductAsync(id, cancellationToken)),
            ChooseImageOutcome.NotAPicture => TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["address"] = ["There is no usable picture at this address."] }),
            _ => TypedResults.NotFound(),
        };

    private static async Task<Results<Ok<LookupDocument>, NotFound>> RemoveChosenImageAsync(Guid id, ChooseImage chooseImage, LookupDocuments documents, CancellationToken cancellationToken) =>
        await chooseImage.UndoAsync(id, cancellationToken) ? TypedResults.Ok(await documents.FindForProductAsync(id, cancellationToken)) : TypedResults.NotFound();

    private static ProductListItem ToListItem(Product product)
    {
        var verdict = Verdict.On(product, ProductQuestion.Read(product.Evidence.Question)!);
        return new ProductListItem
        {
            Id = product.Id,
            Type = product.Type,
            Name = verdict.NameOf(product),
            Brand = product.Brand,
            Mpn = product.PartNumber.Length == 0 ? null : product.PartNumber,
            Eans = [.. product.Eans],
            Status = verdict.Doubts.Count == 0 ? LookupStatus.Found : LookupStatus.Uncertain,
            ImageUrl = product.ToImageSections().Select(image => image.Url).FirstOrDefault(),
            UpdatedAt = product.UpdatedAt,
        };
    }
}
