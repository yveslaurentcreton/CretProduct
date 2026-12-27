using Api.Pages;
using Api.Products;

namespace Api.Lookups.Evidence;

internal enum CodeCheck
{
    No,
    Reported,
    Seen,
}

internal sealed class PageWeights
{
    private readonly Dictionary<int, PageWeight> _weights;

    public PageWeights(IReadOnlyList<EvidencePage> pages, IReadOnlyCollection<string> productCodes) =>
        _weights = pages.ToDictionary(page => page.Id, page => new PageWeight(SiteName.Of(page.Url), page.Kind, CodeOn(page, productCodes)));

    public IEnumerable<PageWeight> All => _weights.Values;

    public IReadOnlyList<int> Known(IEnumerable<int> pages) => [.. pages.Where(_weights.ContainsKey).Distinct().Order()];

    public int CountSites(IEnumerable<int> pages) => pages.Select(page => _weights[page].Site).Distinct().Count();

    // The maker's page about exactly this product, not about its series.
    public bool HasExactMaker(IEnumerable<int> pages) => pages.Any(page => _weights[page] is { Kind: PageKind.Manufacturer, Code: not CodeCheck.No });

    public bool HasMaker(IEnumerable<int> pages) => pages.Any(page => _weights[page].Kind == PageKind.Manufacturer);

    public bool HasDatabase(IEnumerable<int> pages) => pages.Any(page => _weights[page].Kind == PageKind.Database);

    public int CountExact(IEnumerable<int> pages) => pages.Count(page => _weights[page].Code != CodeCheck.No);

    public static CodeCheck CodeOn(EvidencePage page, IReadOnlyCollection<string> codes)
    {
        if (page.SeenCodes.Any(seen => codes.Any(code => IsSameCode(seen, code))))
        {
            return CodeCheck.Seen;
        }

        return page.ReportedCodes.Any(reported => codes.Any(code => IsSameCode(reported, code))) ? CodeCheck.Reported : CodeCheck.No;
    }

    private static bool IsSameCode(string left, string right) =>
        Barcode.Normalize(left) is { } leftEan && Barcode.Normalize(right) is { } rightEan ? leftEan == rightEan : PartNumber.Match(left, right);
}

internal sealed record PageWeight(string Site, PageKind Kind, CodeCheck Code);
