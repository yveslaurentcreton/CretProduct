using Api.Products.Attributes;

namespace Api.Products.Types;

// What films, albums and books have in common.
internal static class CollectibleAttributes
{
    // Not "format": a provider takes that for the keyword of its schema, and leaves it empty.
    public const string Medium = "medium";

    private const int FirstPrintedBook = 1450;

    public static TextAttribute Edition { get; } = new()
    {
        Key = GameType.Edition,
        Label = "Edition",
        Group = AttributeGroups.Version,
        Guidance = "Edition as the title of the product names it, such as Limited Edition, Steelbook, Deluxe Edition or 2nd edition. Not from a list of features. Standard when a page shows the ordinary edition.",
    };

    public static NumberAttribute Discs { get; } = new()
    {
        Key = "discs",
        Label = "Discs",
        Group = AttributeGroups.Version,
        Guidance = "How many discs, records or tapes this version holds.",
        Minimum = 1,
        Maximum = 200,
    };

    public static DateAttribute ReleaseDate(string group) => new()
    {
        Key = "releaseDate",
        Label = "Release date",
        Group = group,
        Guidance = "Release of exactly this version, not of the work itself, as YYYY-MM-DD, or as YYYY-MM or YYYY when a page gives no more.",
        EarliestYear = 1900,
    };

    public static DateAttribute FirstReleased(string group, string guidance) => new()
    {
        Key = "firstReleased",
        Label = "First released",
        Group = group,
        Guidance = $"{guidance} As YYYY-MM-DD, or as YYYY-MM or YYYY when a page gives no more.",
        EarliestYear = FirstPrintedBook,
    };

    public static TextAttribute OriginalTitle(string group) => new()
    {
        Key = "originalTitle",
        Label = "Original title",
        Group = group,
        Guidance = "Title in the language in which the work was made. Only when it differs from the title of this version.",
    };

    public static NumberAttribute Runtime(string group) => new()
    {
        Key = "runtime",
        Label = "Running time",
        Group = group,
        Guidance = "Length in whole minutes: of a film, of all episodes of a series together, or of all tracks of an album.",
        Measure = Measure.Minutes,
        Minimum = 1,
        Maximum = 20_000,
        Tolerance = 0.03m,
    };
}
