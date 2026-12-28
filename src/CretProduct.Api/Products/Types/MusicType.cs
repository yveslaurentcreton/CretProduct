using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class MusicType
{
    public const string Artist = "artist";

    private const string PagesAboutTheCopy = """
        - First pages that show the barcode or the catalogue number of this version, such as Discogs, MusicBrainz, shops and marketplaces. They tell its medium, edition, label, catalogue number, number of discs and release date.
        - Then one page about the album, such as Wikipedia, for the first release, the genre, the number of tracks and the running time.
        - Stop when two sites state each attribute, or when a search for it finds nothing. Three searches are usually enough.
        - medium, edition, discs, tracks, label and releaseDate belong to this version: report them only from pages about it.
        """;

    private static readonly CoverRules Sleeve = new()
    {
        Subject = "an album or single",
        Shown = "the sleeve or case of this release by this artist",
        Front = "the front of the sleeve fills the picture, seen straight on",
        Box = "the sleeve is seen at an angle, or with the disc or something else beside it",
        Other = "there is no sleeve: only a disc or its label, the back, a photo of the artist, or a placeholder",
        Seen = "the artist, the edition and stickers",
        Same = "the artist, title and edition fit this copy. Most versions of an album share one cover, so the ordinary cover fits an ordinary edition in every format",
        Different = "another edition, such as a deluxe or anniversary edition, or other artwork than that of this version",
    };

    public static ProductType Definition { get; } = new("music", "Album or single",
    [
        new ChoiceAttribute
        {
            Key = CollectibleAttributes.Medium,
            Label = "Medium",
            Group = AttributeGroups.Version,
            Guidance = "What this version is on. LP for a 12-inch record with an album, also when there are several.",
            Choices =
            [
                new("CD"), new("LP"), new("10-inch record"), new("7-inch single"), new("12-inch single"), new("CD single", Broader: "CD"), new("Cassette"),
                new("SACD"), new("MiniDisc"), new("Blu-ray Audio"), new("DVD-Audio"),
            ],
        },
        CollectibleAttributes.Edition,
        CollectibleAttributes.Discs,
        new NumberAttribute
        {
            Key = "tracks",
            Label = "Tracks",
            Group = AttributeGroups.Version,
            Guidance = "How many tracks this version has, over all discs.",
            Minimum = 1,
            Maximum = 2_000,
        },
        new TextAttribute
        {
            Key = "label",
            Label = "Label",
            Group = AttributeGroups.Version,
            Guidance = "Record label of this version, as on the sleeve.",
        },
        CollectibleAttributes.ReleaseDate(AttributeGroups.Version),
        // As one text: many a band has a comma in its name.
        new TextAttribute
        {
            Key = Artist,
            Label = "Artist",
            Group = AttributeGroups.Album,
            Guidance = "Artist or band as the cover names it. Various artists for a compilation.",
        },
        new ChoiceAttribute
        {
            Key = "genre",
            Label = "Genre",
            Group = AttributeGroups.Album,
            Guidance = "Main genre, one per page: the first that the page names.",
            Choices =
            [
                new("Pop"), new("Rock"), new("Alternative", Broader: "Rock"), new("Metal", Broader: "Rock"), new("Punk", Broader: "Rock"),
                new("Electronic"), new("Dance", Broader: "Electronic"), new("Hip-hop"), new("R&B"), new("Soul"), new("Funk"), new("Jazz"), new("Blues"),
                new("Classical"), new("Country"), new("Folk"), new("Reggae"), new("Latin"), new("World"), new("Soundtrack"), new("Children"), new("Spoken word"),
            ],
        },
        CollectibleAttributes.Runtime(AttributeGroups.Album),
        CollectibleAttributes.FirstReleased(AttributeGroups.Album, "First release of the album or single in any version."),
    ])
    {
        Research = PagesAboutTheCopy,
        NameAttribute = Artist,
        Cover = Sleeve,
        Labels = new(Brand: null, "Title", "Catalogue number"),
    };
}
