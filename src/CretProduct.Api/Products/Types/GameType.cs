using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class GameType
{
    public const string Platform = "platform";
    public const string Region = "region";
    public const string Edition = "edition";
    public const string BoxLanguage = "boxLanguage";
    public const string AgeRating = "ageRating";
    public const string SeveralLanguages = "Several languages";

    private const string PagesAboutTheCopy = """
        - First pages that show the barcode or the code of this copy, such as shops, marketplaces and collectors' databases. They tell its platform, region, language and edition.
        - Then one or two pages about the game on this platform, such as Wikipedia or a game database, for the publisher, developer, release date and genre.
        - Then the game in the LaunchBox Games Database, for coverPages. This search stands on its own, without any other query beside it, because its results get lost among those of others: site:gamesdb.launchbox-app.com with the title and the platform. Never answer before it.
        - Stop when two sites state each attribute, or when a search for it finds nothing. Four searches are usually enough.
        - region, edition, boxLanguage and ageRating belong to this copy: report them only from pages about it.
        """;

    private static readonly CoverRules Box = new()
    {
        Subject = "a video game",
        Shown = "the box of this game for this platform. The bar, the logo and the shape of the box tell the platform",
        Front = "the front of the box fills the picture, seen straight on",
        Box = "the box is seen at an angle or with something around it",
        Other = "there is no box: a disc, the back, a screenshot, artwork without the logo of a platform, or a placeholder",
        Seen = "the edition, the language of the text and the rating label",
        Same = "the title, edition, language and rating label fit this copy",
        Different = "another edition, a budget range such as Platinum or Selects, a title or text in another language, or the rating label of another region (ESRB in North America, CERO in Japan, USK in Germany, PEGI in the rest of Europe)",
        IsInDatabase = true,
    };

    public static ProductType Definition { get; } = new("game", "Video game",
    [
        new ChoiceAttribute
        {
            Key = Platform,
            Label = "Platform",
            Group = AttributeGroups.Version,
            Guidance = "Console or computer that this copy is for.",
            Choices =
            [
                new("PlayStation"), new("PlayStation 2"), new("PlayStation 3"), new("PlayStation 4"), new("PlayStation 5"), new("PSP"), new("PS Vita"),
                new("Xbox"), new("Xbox 360"), new("Xbox One"), new("Xbox Series X|S"),
                new("Nintendo Switch"), new("Nintendo Switch 2"), new("Wii"), new("Wii U"), new("GameCube"), new("Nintendo 64"), new("SNES"), new("NES"),
                new("Game Boy"), new("Game Boy Color"), new("Game Boy Advance"), new("Nintendo DS"), new("Nintendo 3DS"),
                new("Master System"), new("Mega Drive"), new("Game Gear"), new("Saturn"), new("Dreamcast"),
                new("PC"),
            ],
        },
        new ChoiceAttribute
        {
            Key = Region,
            Label = "Region",
            Group = AttributeGroups.Version,
            Guidance = "Region that this copy was made for. Europe and Australia are PAL, North America is NTSC-U and Japan is NTSC-J, also for a console that plays games of every region.",
            Choices = [new("PAL"), new("NTSC-U"), new("NTSC-J")],
        },
        new TextAttribute
        {
            Key = Edition,
            Label = "Edition",
            Group = AttributeGroups.Version,
            Guidance = "Edition as the title of the product names it, such as Limited Edition, Steelbook or Platinum. Not from a list of features. Standard when a page shows the ordinary edition.",
        },
        new ChoiceAttribute
        {
            Key = BoxLanguage,
            Label = "Box language",
            Group = AttributeGroups.Version,
            Guidance = "Language of the text on the box, such as German for a German version.",
            Choices =
            [
                new(SeveralLanguages), new("English"), new("German"), new("French"), new("Spanish"), new("Italian"), new("Dutch"), new("Portuguese"),
                new("Nordic"), new("Polish"), new("Russian"), new("Japanese"),
            ],
        },
        new ChoiceAttribute
        {
            Key = AgeRating,
            Label = "Age rating",
            Group = AttributeGroups.Version,
            Guidance = "Age rating on the box. A PAL copy has PEGI, or USK in Germany, or ELSPA before 2003, but never ESRB.",
            Choices =
            [
                new("PEGI 3"), new("PEGI 7"), new("PEGI 12"), new("PEGI 16"), new("PEGI 18"),
                new("USK 0"), new("USK 6"), new("USK 12"), new("USK 16"), new("USK 18"),
                new("ELSPA 3+"), new("ELSPA 11+"), new("ELSPA 15+"), new("ELSPA 18+"),
                new("ESRB E"), new("ESRB E10+"), new("ESRB T"), new("ESRB M"),
                new("CERO A"), new("CERO B"), new("CERO C"), new("CERO D"), new("CERO Z"),
            ],
        },
        new ChoiceAttribute
        {
            Key = "genre",
            Label = "Genre",
            Group = AttributeGroups.Game,
            Guidance = "Main genre, one per page. A page that lists both action and adventure means Action-adventure.",
            Choices =
            [
                new("Action"), new("Fighting", Broader: "Action"), new("Platform", Broader: "Action"), new("Shooter", Broader: "Action"), new("Stealth", Broader: "Action"),
                new("Adventure"), new("Action-adventure", Broader: "Adventure"),
                new("Horror"), new("Music"), new("Party"), new("Puzzle"), new("Racing"), new("Role-playing"), new("Simulation"), new("Sports"), new("Strategy"),
            ],
        },
        new TextAttribute
        {
            Key = "developer",
            Label = "Developer",
            Group = AttributeGroups.Game,
            Guidance = "Studio that made the game for this platform, with its name in full.",
        },
        new TextAttribute
        {
            Key = "publisher",
            Label = "Publisher",
            Group = AttributeGroups.Game,
            Guidance = "Company that published this copy, with its name in full: not SCEE but Sony Computer Entertainment Europe.",
        },
        new DateAttribute
        {
            Key = "releaseDate",
            Label = "Release date",
            Group = AttributeGroups.Game,
            Guidance = "First release of the game on this platform in the region of this copy, as YYYY-MM-DD, or as YYYY-MM or YYYY when a page gives no more.",
        },
    ])
    {
        Research = PagesAboutTheCopy,
        NameAttribute = Platform,
        Cover = Box,
        SharesBarcodes = true,
        Labels = new(Brand: null, "Title", "Code"),
    };
}
