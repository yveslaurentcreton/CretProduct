using Api.Lookups.Answers;
using Api.Pages;
using Api.Providers;

namespace Api.Lookups.Evidence;

// Everything that was found about a product, as it was found. What it means is decided when it is read.
internal sealed record EvidenceRecord
{
    // The lookup that found it, and what was asked then.
    public required Guid LookupId { get; init; }

    public required string Question { get; init; }

    public required IReadOnlyList<EvidencePage> Pages { get; init; }

    public required IReadOnlyDictionary<string, IReadOnlyList<Reading>> Readings { get; init; }

    public required IReadOnlyList<EvidenceImage> Images { get; init; }

    public required LookupRun Run { get; init; }

    public EvidenceRecord With(IReadOnlyList<EvidencePage> pages)
    {
        var known = Pages.ToDictionary(page => PageKey.Of(page.Url));
        foreach (var page in pages)
        {
            var key = PageKey.Of(page.Url);
            known[key] = known.TryGetValue(key, out var same)
                ? same with { SeenCodes = [.. same.SeenCodes.Union(page.SeenCodes)], ReportedCodes = [.. same.ReportedCodes.Union(page.ReportedCodes)] }
                : page with { Id = known.Values.Select(other => other.Id).DefaultIfEmpty(0).Max() + 1 };
        }

        return this with { Pages = [.. known.Values.OrderBy(page => page.Id)] };
    }
}

// SeenCodes were found on the page by this service, ReportedCodes by the provider.
internal sealed record EvidencePage
{
    public required int Id { get; init; }

    public required string Url { get; init; }

    public required string Title { get; init; }

    public required PageKind Kind { get; init; }

    public required IReadOnlyList<string> SeenCodes { get; init; }

    public required IReadOnlyList<string> ReportedCodes { get; init; }
}

internal enum PageKind
{
    Manufacturer,
    Shop,
    Database,
    Other,
}

internal sealed record EvidenceImage(string FileName, int Width, int Height, int Page)
{
    // What the provider saw on a cover. Null for a picture that it did not look at.
    public PictureView? View { get; init; }

    public VersionMatch? Version { get; init; }

    public string? Seen { get; init; }
}

internal enum PictureView
{
    // The front fills the picture, seen straight on.
    Front,

    // The box at an angle or among other things.
    Box,

    Other,
}

// Whether what is visible belongs to exactly this version. The best comes first.
internal enum VersionMatch
{
    Same,
    Unclear,
    Different,
}

internal sealed record LookupRun(string Provider, string Model, DateTimeOffset FinishedAt, long DurationMs, ProviderUsage Usage);
