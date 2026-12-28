using Api.Pages;

namespace Api.Lookups.Evidence;

// What a page offers. ShowsCode: it shows an exact code of the product. Product stands in its product data; Shared is
// what it offers to whoever shares the page.
internal sealed record PagePictures(int Page, bool ShowsCode, IReadOnlyList<Uri> Product, IReadOnlyList<Uri> Shared);

internal sealed class PictureCollector(ImageStore images)
{
    private const int MaximumPictures = 3;
    private const int MaximumAttempts = 8;
    private const int MaximumCovers = 4;
    private const int MaximumCoverPages = 8;

    private readonly ImageStore _images = images;

    // A page about another version shows another picture, so only a page with the exact code counts.
    public async Task<IReadOnlyList<EvidenceImage>> CollectAsync(IReadOnlyList<PagePictures> pages, CancellationToken cancellationToken)
    {
        var exact = pages.Where(page => page.ShowsCode).OrderBy(page => page.Page).ToList();
        var candidates = exact.SelectMany(page => page.Product.Select(picture => (Picture: picture, page.Page)))
            .Concat(exact.SelectMany(page => page.Shared.Select(picture => (Picture: picture, page.Page))))
            .DistinctBy(candidate => candidate.Picture)
            .Take(MaximumAttempts);
        var saved = await Task.WhenAll(candidates.Select(candidate => SaveAsync(candidate.Picture, ImageStore.SmallestPicture, candidate.Page, cancellationToken)));
        return [.. saved.OfType<EvidenceImage>().DistinctBy(image => image.FileName).Take(MaximumPictures)];
    }

    // One per page, because the first is usually the front. Someone looks at them before one is chosen, so a page without
    // the code may help out.
    public async Task<IReadOnlyList<EvidenceImage>> CollectCoversAsync(IReadOnlyList<PagePictures> pages, CancellationToken cancellationToken)
    {
        var ordered = pages.OrderByDescending(page => page.ShowsCode).ThenBy(page => page.Page).Take(MaximumCoverPages);
        var saved = await Task.WhenAll(ordered.Select(page => SaveLargestAsync(page, cancellationToken)));
        return [.. saved.OfType<EvidenceImage>().DistinctBy(image => image.FileName).Take(MaximumCovers)];
    }

    // The product data often names a small version of what the page shares.
    private async Task<EvidenceImage?> SaveLargestAsync(PagePictures page, CancellationToken cancellationToken)
    {
        var pictures = page.Product.Take(1).Concat(page.Shared.Take(1)).Distinct();
        var saved = await Task.WhenAll(pictures.Select(picture => SaveAsync(picture, ImageStore.SmallestCover, page.Page, cancellationToken)));
        return saved.OfType<EvidenceImage>().MaxBy(image => image.Width * image.Height);
    }

    private async Task<EvidenceImage?> SaveAsync(Uri picture, int smallestSide, int page, CancellationToken cancellationToken) =>
        await _images.SaveAsync(picture, smallestSide, cancellationToken) is { } saved ? new EvidenceImage(saved.FileName, saved.Width, saved.Height, page) : null;
}
