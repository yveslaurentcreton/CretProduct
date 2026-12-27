namespace Api.Products;

internal sealed class Correction
{
    public Guid ProductId { get; init; }

    public required string Key { get; init; }

    // JSON, in the form of the attribute.
    public required string Value { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
