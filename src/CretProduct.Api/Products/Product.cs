using Api.Lookups.Evidence;

namespace Api.Products;

internal sealed class Product
{
    private readonly List<ProductCode> _codes = [];
    private readonly List<Correction> _corrections = [];

    public Guid Id { get; private init; } = Guid.CreateVersion7();

    public string Type { get; private set; } = "";

    public string Name { get; private set; } = "";

    public string Brand { get; private set; } = "";

    public string Model { get; private set; } = "";

    public string PartNumber { get; private set; } = "";

    public EvidenceRecord Evidence { get; private set; } = null!;

    // Chosen by hand. Like a correction, it outlives what is found later.
    public ChosenImage? ChosenImage { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public IReadOnlyList<ProductCode> Codes => _codes;

    public IReadOnlyList<Correction> Corrections => _corrections;

    public IEnumerable<string> Eans => _codes.Where(code => code.Kind == ProductCodeKind.Ean).Select(code => code.Value).Order();

    // The codes that identify exactly this product on a page.
    public IReadOnlyList<string> ExactCodes => PartNumber.Length == 0 ? [.. Eans] : [PartNumber, .. Eans];

    // Corrections stay: what someone entered by hand outlives what is found later.
    public void Describe(ProductIdentity identity, EvidenceRecord evidence, DateTimeOffset now)
    {
        (Type, Name, Brand, Model, PartNumber) = identity;
        Evidence = evidence;
        UpdatedAt = now;
    }

    // A cover is found after the rest, so nobody has to wait for it.
    public void Illustrate(EvidenceRecord evidence) => Evidence = evidence;

    public void Choose(ChosenImage? image) => ChosenImage = image;

    // Pages that prove another code of the same product join what was found before.
    public void AddPages(IReadOnlyList<EvidencePage> pages) => Evidence = Evidence.With(pages);

    // Versions: those that the code fits, or null when it means exactly this product.
    public void AddCode(ProductCodeKind kind, string value, IReadOnlyList<ProductVersion>? versions = null)
    {
        var code = _codes.Find(known => known.Kind == kind && known.Value == value);
        if (code is null)
        {
            code = new ProductCode { Kind = kind, Value = value };
            _codes.Add(code);
        }

        code.Fits(versions);
    }

    public void Correct(string key, string value, DateTimeOffset now)
    {
        RemoveCorrection(key);
        _corrections.Add(new Correction { Key = key, Value = value, CreatedAt = now });
    }

    public void RemoveCorrection(string key) => _corrections.RemoveAll(correction => correction.Key == key);
}

// Address: where it came from, for a picture that no source of the product gave.
internal sealed record ChosenImage(string FileName, int Width, int Height, string? Address);

internal sealed record ProductIdentity(string Type, string Name, string Brand, string Model, string PartNumber);
