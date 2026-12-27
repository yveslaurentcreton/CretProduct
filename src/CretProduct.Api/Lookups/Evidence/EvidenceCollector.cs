using Api.Lookups.Answers;
using Api.Pages;
using Api.Products;

namespace Api.Lookups.Evidence;

internal sealed record CollectedEvidence(
    IReadOnlyList<EvidencePage> Pages,
    IReadOnlyDictionary<string, IReadOnlyList<Reading>> Readings,
    IReadOnlyList<PagePictures> Pictures)
{
    // Where the provider found the game in the cover database.
    public IReadOnlyList<string> CoverPages { get; init; } = [];
}

internal sealed class EvidenceCollector(PageReader reader)
{
    private const int MaximumPages = 12;

    private readonly PageReader _reader = reader;

    public async Task<IReadOnlyList<CheckedPage>> CheckAsync(IReadOnlyList<ReportedPage> pages, IReadOnlyCollection<string> codes, CancellationToken cancellationToken) =>
        await Task.WhenAll(pages.Where(HasWebAddress).Take(MaximumPages).Select(page => CheckAsync(page, codes, cancellationToken)));

    // The readings refer to the pages that came with them. EarlierPages: those of the answer before.
    public static CollectedEvidence Collect(
        string brand,
        IReadOnlyList<CheckedPage> earlierPages,
        IReadOnlyList<CheckedPage> pages,
        IReadOnlyDictionary<string, IReadOnlyList<Reading>> readings,
        IReadOnlyCollection<string> visitedPages)
    {
        var groups = MergePages(brand, [.. earlierPages, .. pages], visitedPages).ToDictionary(page => PageKey.Of(page.Url));
        var newIds = pages
            .Where(page => groups.ContainsKey(PageKey.Of(page.Reported.Url)))
            .GroupBy(page => page.Reported.Id)
            .ToDictionary(page => page.Key, page => groups[PageKey.Of(page.First().Reported.Url)].Id);
        var renumbered = readings.ToDictionary(attribute => attribute.Key, attribute => Renumber(attribute.Value, newIds));
        var pictures = pages.Concat(earlierPages)
            .Where(page => page.Content is not null && groups.ContainsKey(PageKey.Of(page.Reported.Url)))
            .Select(page => new PagePictures(groups[PageKey.Of(page.Reported.Url)].Id, page.Content!.Codes.Count > 0, page.Content.ProductImages, page.Content.SharedImages))
            .DistinctBy(page => page.Page);
        return new CollectedEvidence([.. groups.Values.OrderBy(page => page.Id)], renumbered, [.. pictures]);
    }

    // One page per address, the best evidence first. A page that neither the provider nor this service visited is dropped.
    public static IReadOnlyList<EvidencePage> MergePages(string brand, IReadOnlyList<CheckedPage> pages, IReadOnlyCollection<string> visitedPages)
    {
        var visited = visitedPages.Select(PageKey.Of).ToHashSet();
        return
        [
            .. pages
                .GroupBy(page => PageKey.Of(page.Reported.Url))
                .Where(group => visited.Contains(group.Key) || group.Any(page => page.Content is not null))
                .Select(group => Merge(brand, [.. group]))
                .OrderByDescending(page => page.Kind == PageKind.Manufacturer)
                .ThenByDescending(page => page.SeenCodes.Count > 0)
                .ThenByDescending(page => page.ReportedCodes.Count > 0)
                .Select((page, index) => page with { Id = index + 1 }),
        ];
    }

    // The address is shown as a link, so nothing but a page on the web gets through.
    private static bool HasWebAddress(ReportedPage page) => Uri.TryCreate(page.Url, UriKind.Absolute, out var address) && PublicAddress.IsAllowed(address);

    private async Task<CheckedPage> CheckAsync(ReportedPage page, IReadOnlyCollection<string> codes, CancellationToken cancellationToken) =>
        new(page, await _reader.ReadAsync(new Uri(page.Url), codes, cancellationToken));

    private static EvidencePage Merge(string brand, IReadOnlyList<CheckedPage> pages)
    {
        var first = pages[0].Reported;
        return new EvidencePage
        {
            Id = 0,
            Url = first.Url,
            Title = pages.Select(page => page.Reported.Title.Trim()).FirstOrDefault(title => title.Length > 0, SiteName.Of(first.Url)),
            Kind = KindOf(first, brand),
            SeenCodes = [.. pages.SelectMany(page => page.Content?.Codes ?? []).Distinct()],
            ReportedCodes = [.. pages.SelectMany(page => page.Reported.Codes).Distinct()],
        };
    }

    // Only the site's own name makes it the maker's, not what a provider calls it.
    private static PageKind KindOf(ReportedPage page, string brand)
    {
        if (SiteName.BelongsTo(page.Url, brand))
        {
            return PageKind.Manufacturer;
        }

        return page.Kind switch
        {
            "shop" => PageKind.Shop,
            "database" => PageKind.Database,
            _ => PageKind.Other,
        };
    }

    private static IReadOnlyList<Reading> Renumber(IReadOnlyList<Reading> readings, Dictionary<int, int> newIds) =>
    [
        .. readings
            .Select(reading => reading with { Sources = [.. reading.Sources.Where(newIds.ContainsKey).Select(source => newIds[source]).Distinct().Order()] })
            .Where(reading => reading.Sources.Count > 0),
    ];
}

internal sealed record CheckedPage(ReportedPage Reported, PageContent? Content);
