using System.Text.Json;
using Api.Pages;
using Api.Products;
using Api.Products.Attributes;
using Api.Products.Types;

namespace Api.Lookups.Evidence;

internal enum Doubt
{
    // The asked barcode, or the type number, was not found on a page.
    CodeNotSeen,

    // Less than half of what is known stands on two sites.
    OneSource,

    // The question was a name that fits several versions.
    SeveralMatches,
}

internal sealed record AttributeVerdict(AttributeDefinition Attribute, JudgedAttribute? Judged);

// What the evidence and the corrections say about a product, by the attribute list of today.
internal sealed class Verdict
{
    private const int EnoughSites = 2;

    private Verdict(IReadOnlyList<AttributeVerdict> attributes, IReadOnlyList<Doubt> doubts) => (Attributes, Doubts) = (attributes, doubts);

    // Every attribute of the product's type, in its fixed order.
    public IReadOnlyList<AttributeVerdict> Attributes { get; }

    public IReadOnlyList<Doubt> Doubts { get; }

    public string? TextOf(string key) => Attributes.FirstOrDefault(verdict => verdict.Attribute.Key == key)?.Judged?.Value.ToString();

    // A title that comes out for several platforms is only clear with the platform beside it.
    public string NameOf(Product product) =>
        ProductTypes.Find(product.Type)?.NameAttribute is { } key && TextOf(key) is { } detail ? $"{product.Name} ({detail})" : product.Name;

    // The question matters: a page that proves the type number says nothing about a barcode.
    public static Verdict On(Product product, ProductQuestion question)
    {
        var weights = new PageWeights(product.Evidence.Pages, product.ExactCodes);
        var attributes = (ProductTypes.Find(product.Type)?.Attributes ?? []).Select(attribute => new AttributeVerdict(attribute, Judge(attribute, product, weights))).ToList();
        return new Verdict(attributes, [.. DoubtsAbout(product, question, attributes)]);
    }

    // Our own reading of one page is enough. The provider's word counts when two sites carry it.
    public static bool IsProven(Product product, ProductQuestion question)
    {
        var asked = question.Ean is { } ean ? [ean] : product.ExactCodes;
        var pages = product.Evidence.Pages.ToLookup(page => PageWeights.CodeOn(page, asked));
        return pages[CodeCheck.Seen].Any() || pages[CodeCheck.Reported].Select(page => SiteName.Of(page.Url)).Distinct().Count() >= EnoughSites;
    }

    private static JudgedAttribute? Judge(AttributeDefinition attribute, Product product, PageWeights weights)
    {
        var found = AttributeJudge.Judge(attribute, product.Evidence.Readings.GetValueOrDefault(attribute.Key) ?? [], weights);
        var correction = product.Corrections.FirstOrDefault(correction => correction.Key == attribute.Key);
        return correction is not null && attribute.Normalize(JsonElement.Parse(correction.Value), unit: null) is { } corrected
            ? AttributeJudge.Correct(attribute, corrected, found)
            : found;
    }

    private static IEnumerable<Doubt> DoubtsAbout(Product product, ProductQuestion question, List<AttributeVerdict> attributes)
    {
        if (!IsProven(product, question))
        {
            yield return Doubt.CodeNotSeen;
        }

        var known = attributes.Select(attribute => attribute.Judged).OfType<JudgedAttribute>().ToList();
        if (known.Count(judged => judged.Certainty is Certainty.Confirmed or Certainty.Corrected) * 2 < known.Count || known.Count == 0)
        {
            yield return Doubt.OneSource;
        }

        if (product.Codes.Any(code => code.IsAmbiguous && code.Value == question.Key))
        {
            yield return Doubt.SeveralMatches;
        }
    }
}
