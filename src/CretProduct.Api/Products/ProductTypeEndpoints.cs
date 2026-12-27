using Api.Products.Attributes;
using Api.Products.Types;

namespace Api.Products;

internal sealed record ProductTypeItem(string Key, string Name, IdentityLabels Labels, IReadOnlyList<AttributeItem> Attributes);

internal sealed record AttributeItem
{
    public required string Key { get; init; }

    public required string Label { get; init; }

    public required string Group { get; init; }

    public required AttributeForm Form { get; init; }

    public required string? Unit { get; init; }

    public required IReadOnlyList<string> Options { get; init; }
}

internal static class ProductTypeEndpoints
{
    public static void MapProductTypes(this IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/product-types", () => TypedResults.Ok<IReadOnlyList<ProductTypeItem>>([.. ProductTypes.All.Select(ToItem)]));

    private static ProductTypeItem ToItem(ProductType type) => new(type.Key, type.Name, type.Labels, [.. type.Attributes.Select(ToItem)]);

    private static AttributeItem ToItem(AttributeDefinition attribute)
    {
        return new AttributeItem
        {
            Key = attribute.Key,
            Label = attribute.Label,
            Group = attribute.Group,
            Form = attribute.Form,
            Unit = attribute.Unit,
            Options = attribute.Options,
        };
    }
}
