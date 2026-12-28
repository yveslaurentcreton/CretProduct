using Api.Products.Attributes;

namespace Api.Products.Types;

internal sealed record ProductType(string Key, string Name, IReadOnlyList<AttributeDefinition> Attributes)
{
    // Which pages a provider reads. Null for the usual way: the maker's page first, then two other sites.
    public string? Research { get; init; }

    // The attribute that belongs in the name, because one title comes out in several versions of it. Such a product is
    // named by its title, without the brand.
    public string? NameAttribute { get; init; }

    // How to recognize the front of the box of exactly this version. Null when any picture of the product will do.
    public CoverRules? Cover { get; init; }

    public bool HasCover => Cover is not null;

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

// What someone who looks at a picture is told, as the rest of a sentence. IsInDatabase: whether the LaunchBox Games
// Database has scans of it.
internal sealed record CoverRules
{
    public required string Subject { get; init; }

    public required string Shown { get; init; }

    public required string Front { get; init; }

    public required string Box { get; init; }

    public required string Other { get; init; }

    public required string Seen { get; init; }

    public required string Same { get; init; }

    public required string Different { get; init; }

    public bool IsInDatabase { get; init; }
}

// What the parts of a product's identity are called. Null for a part that stands among the attributes.
internal sealed record IdentityLabels(string? Brand, string Model, string PartNumber);
