using Api.Products.Attributes;

namespace Api.Products.Types;

internal sealed record ProductType(string Key, string Name, IReadOnlyList<AttributeDefinition> Attributes)
{
    // Which pages a provider reads. Null for the usual way: the maker's page first, then two other sites.
    public string? Research { get; init; }

    // The attribute that belongs in the name, because one title comes out in several versions of it. Such a product is
    // named by its title, without the brand.
    public string? NameAttribute { get; init; }

    // Whether the picture has to be the front of the box of exactly this version.
    public bool HasCover { get; init; }

    // Whether versions in other languages may carry the same barcode. Then only the code on the product tells them apart.
    public bool SharesBarcodes { get; init; }

    public IdentityLabels Labels { get; init; } = new("Brand", "Model", "Type number");

    public AttributeDefinition? FindAttribute(string key) => Attributes.FirstOrDefault(attribute => attribute.Key == key);

    // Put together here, so every product is named the same way.
    public string NameOf(string brand, string model)
    {
        var isComplete = NameAttribute is not null || model.StartsWith(brand, StringComparison.OrdinalIgnoreCase);
        return isComplete ? model.Trim() : $"{brand.Trim()} {model.Trim()}".Trim();
    }
}

// What the parts of a product's identity are called. Null for a part that stands among the attributes.
internal sealed record IdentityLabels(string? Brand, string Model, string PartNumber);
