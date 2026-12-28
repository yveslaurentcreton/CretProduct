using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class FilmType
{
    public const string Season = "season";

    private const string PagesAboutTheCopy = """
        - First pages that show the barcode of this copy, such as shops, marketplaces and collectors' databases. They tell its medium, edition, region code, languages, subtitles and number of discs.
        - Then one or two pages about the film or series, such as Wikipedia or a film database, for the director, the actors, the first release, the running time and the genre.
        - Stop when two sites state each attribute, or when a search for it finds nothing. Four searches are usually enough.
        - medium, season, edition, regionCode, discs, audioLanguages, subtitles, ageRating and releaseDate belong to this copy: report them only from pages about it.
        """;

    private static readonly CoverRules Case = new()
    {
        Subject = "a film or series on disc or tape",
        Shown = "the case of this film or series. A bar or logo and the shape of the case tell the format",
        Front = "the front of the case fills the picture, seen straight on",
        Box = "the case is seen at an angle or with something around it",
        Other = "there is no case: a disc, the back, a still from the film, a cinema poster, or a placeholder",
        Seen = "the format, the season, the edition and the language of the text",
        Same = "the title, format, season, edition and language of the text fit this copy, as far as they can be seen",
        Different = "another format, season or edition, or a title or text in another language",
    };

    public static ProductType Definition { get; } = new("film", "Film or series",
    [
        new ChoiceAttribute
        {
            Key = CollectibleAttributes.Medium,
            Label = "Medium",
            Group = AttributeGroups.Version,
            Guidance = "What this copy is on. A box with a 4K disc and a Blu-ray is 4K Ultra HD, and one with a Blu-ray and a DVD is Blu-ray.",
            Choices =
            [
                new("DVD"), new("Blu-ray"), new("4K Ultra HD"), new("Blu-ray 3D"), new("HD DVD"), new("UMD"), new("VHS"), new("LaserDisc"), new("Video CD"),
            ],
        },
        new TextAttribute
        {
            Key = Season,
            Label = "Season",
            Group = AttributeGroups.Version,
            Guidance = "Number of the season of a series that this copy holds, such as 1 or 1-3. Nothing for a film.",
        },
        CollectibleAttributes.Edition,
        CollectibleAttributes.Discs,
        new ChoiceAttribute
        {
            Key = "regionCode",
            Label = "Region code",
            Group = AttributeGroups.Version,
            Guidance = "Region of the players that can read the disc: a number for a DVD, a letter for a Blu-ray. When a page names several, the one of Europe: 2 or B.",
            Choices =
            [
                new("1"), new("2"), new("3"), new("4"), new("5"), new("6"), new("A"), new("B"), new("C"), new("Region free"),
            ],
        },
        new NamesAttribute
        {
            Key = "audioLanguages",
            Label = "Spoken languages",
            Group = AttributeGroups.Version,
            Guidance = "Languages of the sound on this copy, by their English names and separated by commas, such as English, French.",
        },
        new NamesAttribute
        {
            Key = "subtitles",
            Label = "Subtitles",
            Group = AttributeGroups.Version,
            Guidance = "Languages of the subtitles on this copy, by their English names and separated by commas, such as Dutch, French.",
        },
        new ChoiceAttribute
        {
            Key = GameType.AgeRating,
            Label = "Age rating",
            Group = AttributeGroups.Version,
            Guidance = "Age rating on the case, with its system: Kijkwijzer in the Netherlands, KT or KNT in Belgium, FSK in Germany, BBFC in the United Kingdom, CNC in France and MPA in the United States.",
            Choices =
            [
                new("Kijkwijzer AL"), new("Kijkwijzer 6"), new("Kijkwijzer 9"), new("Kijkwijzer 12"), new("Kijkwijzer 14"), new("Kijkwijzer 16"), new("Kijkwijzer 18"),
                new("KT"), new("KNT"),
                new("FSK 0"), new("FSK 6"), new("FSK 12"), new("FSK 16"), new("FSK 18"),
                new("BBFC U"), new("BBFC PG"), new("BBFC 12"), new("BBFC 15"), new("BBFC 18"),
                new("CNC U"), new("CNC 10"), new("CNC 12"), new("CNC 16"), new("CNC 18"),
                new("MPA G"), new("MPA PG"), new("MPA PG-13"), new("MPA R"), new("MPA NC-17"),
            ],
        },
        CollectibleAttributes.ReleaseDate(AttributeGroups.Version),
        new ChoiceAttribute
        {
            Key = "genre",
            Label = "Genre",
            Group = AttributeGroups.Film,
            Guidance = "Main genre, one per page: the first that the page names.",
            Choices =
            [
                new("Action"), new("Adventure"), new("Animation"), new("Biography"), new("Comedy"), new("Concert"), new("Crime"), new("Documentary"), new("Drama"),
                new("Family"), new("Fantasy"), new("History"), new("Horror"), new("Musical"), new("Mystery"), new("Romance"), new("Science fiction"),
                new("Sport"), new("Thriller"), new("War"), new("Western"),
            ],
        },
        new NamesAttribute
        {
            Key = "director",
            Label = "Director",
            Group = AttributeGroups.Film,
            Guidance = "Who directed the film, or who created the series. First name first, several separated by commas.",
        },
        new NamesAttribute
        {
            Key = "actors",
            Label = "Actors",
            Group = AttributeGroups.Film,
            Guidance = "The leading actors, at most four, in the order of the page. First name first, separated by commas.",
            IsSelection = true,
        },
        new TextAttribute
        {
            Key = "studio",
            Label = "Studio",
            Group = AttributeGroups.Film,
            Guidance = "Company that brought this copy out, with its name in full.",
        },
        CollectibleAttributes.Runtime(AttributeGroups.Film),
        CollectibleAttributes.FirstReleased(AttributeGroups.Film, "First release in cinemas, or the first broadcast of this season."),
        CollectibleAttributes.OriginalTitle(AttributeGroups.Film),
    ])
    {
        Research = PagesAboutTheCopy,
        NameAttribute = CollectibleAttributes.Medium,
        Cover = Case,
        Labels = new(Brand: null, "Title", "Code"),
    };
}
