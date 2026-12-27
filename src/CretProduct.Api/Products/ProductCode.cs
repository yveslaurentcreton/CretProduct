namespace Api.Products;

internal enum ProductCodeKind
{
    Ean,
    PartNumber,

    // A name or other text that led to the product.
    Question,
}

internal sealed class ProductCode
{
    public required ProductCodeKind Kind { get; init; }

    public required string Value { get; init; }

    // The question fits several versions; this product is the best guess.
    public bool IsAmbiguous { get; private set; }

    // The versions that it fits, to choose from.
    public IReadOnlyList<ProductVersion> Versions { get; private set; } = [];

    public Guid ProductId { get; init; }

    public void Fits(IReadOnlyList<ProductVersion>? versions) => (IsAmbiguous, Versions) = (versions is not null, versions ?? []);
}

// Name: what sets it apart from the other versions. PartNumber and Ean are empty when they are not known.
internal sealed record ProductVersion(string Name, string PartNumber, string Ean);
