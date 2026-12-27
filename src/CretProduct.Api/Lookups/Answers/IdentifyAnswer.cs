using Api.Products;

namespace Api.Lookups.Answers;

// Versions: what the question may mean when it fits several. Attributes: only when the question named the product type.
internal sealed record IdentifyAnswer(
    bool Found,
    bool SeveralMatches,
    ReportedProduct Product,
    IReadOnlyList<ReportedPage> Sources,
    IReadOnlyList<ProductVersion>? Versions = null,
    IReadOnlyDictionary<string, IReadOnlyList<Reading>>? Attributes = null,
    IReadOnlyList<string>? CoverPages = null);

internal sealed record ReportedProduct(string Brand, string Model, string PartNumber, IReadOnlyList<string> Eans, string? Type = null);

// Id is the provider's own number for the page; readings refer to it.
internal sealed record ReportedPage(int Id, string Url, string Title, string Kind, IReadOnlyList<string> Codes);
