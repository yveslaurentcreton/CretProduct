using Api.Lookups.Evidence;
using Api.Pages;
using Api.Products;

namespace Api.Lookups.Documents;

internal static class SectionMappings
{
    public static ProductSection ToSection(this Product product, Verdict verdict)
    {
        return new ProductSection
        {
            Id = product.Id,
            Type = product.Type,
            Name = verdict.NameOf(product),
            Brand = product.Brand,
            Model = product.Model,
            Mpn = product.PartNumber.Length == 0 ? null : product.PartNumber,
            Eans = [.. product.Eans],
        };
    }

    public static AttributeSection ToSection(this AttributeVerdict verdict)
    {
        return new AttributeSection
        {
            Key = verdict.Attribute.Key,
            Value = verdict.Judged?.Value,
            Unit = verdict.Attribute.Unit,
            Certainty = verdict.Judged?.Certainty,
            Sources = verdict.Judged?.Pages ?? [],
            Deviations = [.. (verdict.Judged?.Deviations ?? []).Select(deviation => new DeviationSection(deviation.Value, deviation.Pages))],
        };
    }

    // What someone chose goes first.
    public static IReadOnlyList<ImageSection> ToImageSections(this Product product)
    {
        var chosen = product.ChosenImage;
        var images = product.Evidence.Images.Select(image => image.ToSection(image.FileName == chosen?.FileName)).ToList();
        if (chosen is not null && !images.Exists(image => image.Chosen))
        {
            images.Add(chosen.ToSection());
        }

        return [.. images.OrderByDescending(image => image.Chosen)];
    }

    private static ImageSection ToSection(this EvidenceImage image, bool isChosen)
    {
        return new ImageSection
        {
            Url = ImageRoutes.UrlOf(image.FileName),
            Width = image.Width,
            Height = image.Height,
            Source = image.Page,
            View = image.View,
            Version = image.Version,
            Seen = image.Seen,
            Chosen = isChosen,
        };
    }

    private static ImageSection ToSection(this ChosenImage image)
    {
        return new ImageSection
        {
            Url = ImageRoutes.UrlOf(image.FileName),
            Width = image.Width,
            Height = image.Height,
            Source = null,
            View = null,
            Version = null,
            Seen = null,
            Chosen = true,
        };
    }

    public static SourceSection ToSection(this EvidencePage page, Product product) =>
        new(page.Id, page.Url, page.Title, page.Kind, PageWeights.CodeOn(page, product.ExactCodes));

    public static RunSection ToSection(this LookupRun run) => new(run.Provider, run.Model, run.FinishedAt, run.DurationMs, run.Usage);

    public static RunSection? ToRunSection(this Lookup lookup)
    {
        return lookup is { StartedAt: { } startedAt, FinishedAt: { } finishedAt }
            ? new RunSection(lookup.ProviderName, lookup.ModelName, finishedAt, (long)(finishedAt - startedAt).TotalMilliseconds, lookup.Usage)
            : null;
    }
}
