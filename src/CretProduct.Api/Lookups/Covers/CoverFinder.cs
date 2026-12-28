using System.Collections.Frozen;
using Api.Lookups.Answers;
using Api.Lookups.Evidence;
using Api.Pages;
using Api.Products.Types;
using Api.Providers;

namespace Api.Lookups.Covers;

internal sealed record FoundCovers(EvidenceRecord Evidence, ProviderUsage Usage);

// Gathers pictures of the box, lets the provider look at them and puts the front of exactly this copy first.
internal sealed partial class CoverFinder(CoverDatabase database, PictureCollector pictures, ImageStore images, ProviderCaller providers, ILogger<CoverFinder> logger)
{
    private const int MaximumFromDatabase = 4;

    // From this side on, a larger picture is not a better cover.
    private const int GoodSide = 600;

    // Beyond this it is only slower to load.
    private const int LargeSide = 2400;

    // The rest of the result is there already, so a cover is not worth a long wait.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private static readonly FrozenDictionary<string, string[]> RegionsOf = new Dictionary<string, string[]>
    {
        ["PAL"] = ["Europe", "United Kingdom", "World"],
        ["NTSC-U"] = ["North America", "United States", "Canada", "World"],
        ["NTSC-J"] = ["Japan", "Asia", "World"],
    }.ToFrozenDictionary();

    private static readonly FrozenDictionary<string, string> CountryOf = new Dictionary<string, string>
    {
        ["German"] = "Germany",
        ["French"] = "France",
        ["Spanish"] = "Spain",
        ["Italian"] = "Italy",
        ["Dutch"] = "The Netherlands",
        ["Portuguese"] = "Portugal",
        ["Polish"] = "Poland",
        ["Russian"] = "Russia",
    }.ToFrozenDictionary();

    private readonly CoverDatabase _database = database;
    private readonly PictureCollector _pictures = pictures;
    private readonly ImageStore _images = images;
    private readonly ProviderCaller _providers = providers;
    private readonly ILogger<CoverFinder> _logger = logger;

    public async Task<FoundCovers> FindAsync(EvidenceRecord evidence, CollectedEvidence collected, CoverRules rules, CoverSubject copy, Provider provider, CancellationToken cancellationToken)
    {
        var fromPages = _pictures.CollectCoversAsync(collected.Pictures, cancellationToken);
        var page = !rules.IsInDatabase || copy.Platform is null ? null : await _database.FindAsync(collected.CoverPages, copy.Title, copy.Platform, cancellationToken);
        var (extended, databasePage) = AddPage(evidence, page);
        var fromDatabase = page is null ? [] : await SaveAsync(Choose(page.Fronts, copy), databasePage, cancellationToken);
        IReadOnlyList<EvidenceImage> found = [.. fromDatabase.Concat(await fromPages).DistinctBy(image => image.FileName)];
        var (covers, usage) = found.Count == 0 ? (found, ProviderUsage.None) : await LookAsync(rules, copy, found, provider, cancellationToken);

        // A game under another name may be another game. Without someone who looked, its covers are left out.
        var certain = page is { HasAskedTitle: false } ? [.. covers.Where(cover => cover.View is not null || cover.Page != databasePage)] : covers;
        var isSource = certain.Any(cover => cover.Page == databasePage);
        return new FoundCovers((isSource ? extended : evidence) with { Images = certain }, usage);
    }

    // The provider may have named the page of the database as well. It then has a number already.
    private static (EvidenceRecord Evidence, int Page) AddPage(EvidenceRecord evidence, CoverPage? page)
    {
        if (page is null)
        {
            return (evidence, 0);
        }

        var address = page.Address.AbsoluteUri;
        var extended = evidence.With([new EvidencePage { Id = 0, Url = address, Title = page.Title, Kind = PageKind.Database, SeenCodes = [], ReportedCodes = [] }]);
        return (extended, extended.Pages.First(other => PageKey.Of(other.Url) == PageKey.Of(address)).Id);
    }

    private async Task<IReadOnlyList<EvidenceImage>> SaveAsync(IEnumerable<CoverFront> fronts, int page, CancellationToken cancellationToken)
    {
        var saved = await Task.WhenAll(fronts.Select(front => _images.SaveAsync(front.Picture, ImageStore.SmallestCover, cancellationToken)));
        return [.. saved.OfType<StoredImage>().Select(image => new EvidenceImage(image.FileName, image.Width, image.Height, page))];
    }

    // The country of the copy first, then its region. Several of one region may be several editions.
    private static IEnumerable<CoverFront> Choose(IReadOnlyList<CoverFront> fronts, CoverSubject copy)
    {
        var country = copy.AgeRating?.StartsWith("USK", StringComparison.Ordinal) == true ? "Germany" : CountryOf.GetValueOrDefault(copy.BoxLanguage ?? "");
        string[] wanted = [.. new[] { country }.OfType<string>(), .. RegionsOf.GetValueOrDefault(copy.Region ?? "") ?? []];
        var fitting = OnlyIfAny(fronts, front => wanted.Contains(front.Region));
        return OnlyIfAny(fitting, front => Math.Min(front.Width, front.Height) is >= GoodSide and <= LargeSide)
            .OrderBy(front => Array.IndexOf(wanted, front.Region))
            .Take(MaximumFromDatabase);
    }

    private static IReadOnlyList<CoverFront> OnlyIfAny(IReadOnlyList<CoverFront> fronts, Func<CoverFront, bool> isWanted) =>
        fronts.Any(isWanted) ? [.. fronts.Where(isWanted)] : fronts;

    private async Task<(IReadOnlyList<EvidenceImage> Covers, ProviderUsage Usage)> LookAsync(
        CoverRules rules,
        CoverSubject copy,
        IReadOnlyList<EvidenceImage> found,
        Provider provider,
        CancellationToken cancellationToken)
    {
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limited.CancelAfter(Patience);
        try
        {
            var task = LookupTasks.Look(rules, copy, [.. found.Select(image => _images.FindFile(image.FileName)!)]);
            var reply = await _providers.AskAsync<LookAnswer>(provider, task, new Progress<int>(), limited.Token);
            var pictures = reply.Content.Pictures;
            return (pictures.Count == 0 ? found : Order(found, pictures), reply.Usage);
        }
        catch (ProviderException exception)
        {
            // Not every model can look at pictures. The order in which they were found is a fair guess.
            LogNotLooked(exception);
            return (found, exception.Usage);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogNotLooked(exception);
            return (found, ProviderUsage.None);
        }
    }

    // The version matters most: a photo of the right edition says more than a clean scan of another one.
    private static IReadOnlyList<EvidenceImage> Order(IReadOnlyList<EvidenceImage> images, IReadOnlyList<SeenPicture> seen) =>
    [
        .. seen
            .Where(picture => picture.Shown && picture.Number >= 1 && picture.Number <= images.Count)
            .DistinctBy(picture => picture.Number)
            .Select(picture => images[picture.Number - 1] with
            {
                View = Enum.TryParse<PictureView>(picture.View, ignoreCase: true, out var view) ? view : PictureView.Other,
                Version = Enum.TryParse<VersionMatch>(picture.Version, ignoreCase: true, out var version) ? version : VersionMatch.Unclear,
                Seen = picture.Seen.Trim(),
            })
            .Where(image => image.View != PictureView.Other)
            .OrderBy(image => image.Version)
            .ThenBy(image => image.View)
            .ThenByDescending(image => Math.Min(GoodSide, Math.Min(image.Width, image.Height))),
    ];

    [LoggerMessage(Level = LogLevel.Warning, Message = "The provider did not look at the covers.")]
    private partial void LogNotLooked(Exception exception);
}
