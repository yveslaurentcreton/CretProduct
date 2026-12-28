using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class BookType
{
    public const string Key = "book";
    public const string Binding = "binding";
    public const string Author = "author";
    public const string Language = "language";
    public const string Publisher = "publisher";

    private const string PagesAboutTheCopy = """
        - First pages that show the ISBN of this copy, such as the publisher, shops and catalogues of libraries. They tell its binding, edition, language, publisher, number of pages and release date.
        - Then one page about the work, such as Wikipedia or a book database, for the first publication, the original title, the series and the genre.
        - Stop when two sites state each attribute, or when a search for it finds nothing. Three searches are usually enough.
        - binding, edition, language, publisher, pages and releaseDate belong to this copy: report them only from pages about it.
        """;

    private static readonly CoverRules Front = new()
    {
        Subject = "a book",
        Shown = "the cover of this book by this author",
        Front = "the front cover fills the picture, seen straight on",
        Box = "the book is seen at an angle or with something around it",
        Other = "there is no front cover: the back, the spine alone, a page, a photo of the author, or a placeholder",
        Seen = "the language of the title, the publisher and the edition",
        Same = "the title is in the language of this copy, and the publisher and edition fit as far as they can be seen",
        Different = "a title in another language, another publisher, or the name of another edition",
    };

    public static ProductType Definition { get; } = new(Key, "Book",
    [
        new ChoiceAttribute
        {
            Key = Binding,
            Label = "Binding",
            Group = AttributeGroups.Version,
            Guidance = "How this copy is bound.",
            Choices =
            [
                new("Paperback"), new("Mass-market paperback", Broader: "Paperback"), new("Hardcover"), new("Leather-bound", Broader: "Hardcover"), new("Board book"),
                new("Spiral-bound"), new("Box set"),
            ],
        },
        CollectibleAttributes.Edition,
        new ChoiceAttribute
        {
            Key = Language,
            Label = "Language",
            Group = AttributeGroups.Version,
            Guidance = "Language in which this copy is written.",
            Choices =
            [
                new("Several languages"), new("English"), new("Dutch"), new("French"), new("German"), new("Spanish"), new("Italian"), new("Portuguese"),
                new("Swedish"), new("Danish"), new("Norwegian"), new("Finnish"), new("Icelandic"), new("Polish"), new("Czech"), new("Hungarian"), new("Romanian"),
                new("Greek"), new("Turkish"), new("Russian"), new("Ukrainian"), new("Arabic"), new("Hebrew"), new("Japanese"), new("Chinese"), new("Korean"),
                new("Latin"), new("Frisian"), new("Afrikaans"),
            ],
        },
        new TextAttribute
        {
            Key = Publisher,
            Label = "Publisher",
            Group = AttributeGroups.Version,
            Guidance = "Company that published this copy, with its name in full.",
        },
        new NumberAttribute
        {
            Key = "pages",
            Label = "Pages",
            Group = AttributeGroups.Version,
            Guidance = "Number of pages of this copy.",
            Minimum = 1,
            Maximum = 20_000,
            Tolerance = 0.03m,
        },
        CollectibleAttributes.ReleaseDate(AttributeGroups.Version),
        new NamesAttribute
        {
            Key = Author,
            Label = "Author",
            Group = AttributeGroups.Book,
            Guidance = "Who wrote the book, or who made the comic. Not a translator or an illustrator. First name first, several separated by commas.",
        },
        new TextAttribute
        {
            Key = "series",
            Label = "Series",
            Group = AttributeGroups.Book,
            Guidance = "Name of the series of which this book is a part, without its number. Nothing for a book on its own.",
        },
        new TextAttribute
        {
            Key = "volume",
            Label = "Volume",
            Group = AttributeGroups.Book,
            Guidance = "Number of this book in its series, such as 3.",
        },
        new ChoiceAttribute
        {
            Key = "genre",
            Label = "Genre",
            Group = AttributeGroups.Book,
            Guidance = "Main genre, one per page: the most precise one that the page names.",
            Choices =
            [
                new("Fiction"), new("Fantasy", Broader: "Fiction"), new("Science fiction", Broader: "Fiction"), new("Crime and thriller", Broader: "Fiction"), new("Horror", Broader: "Fiction"),
                new("Romance", Broader: "Fiction"), new("Historical fiction", Broader: "Fiction"), new("Young adult"), new("Children"), new("Comics"), new("Poetry"), new("Drama"),
                new("Non-fiction"), new("Biography", Broader: "Non-fiction"), new("History", Broader: "Non-fiction"), new("Science", Broader: "Non-fiction"), new("Nature", Broader: "Non-fiction"),
                new("Travel", Broader: "Non-fiction"), new("Cooking", Broader: "Non-fiction"), new("Art", Broader: "Non-fiction"), new("Health", Broader: "Non-fiction"),
                new("Business", Broader: "Non-fiction"), new("Computing", Broader: "Non-fiction"), new("Religion", Broader: "Non-fiction"), new("Philosophy", Broader: "Non-fiction"),
                new("Reference", Broader: "Non-fiction"),
            ],
        },
        CollectibleAttributes.FirstReleased(AttributeGroups.Book, "First publication of the work, in its original language."),
        CollectibleAttributes.OriginalTitle(AttributeGroups.Book),
    ])
    {
        Research = PagesAboutTheCopy,
        NameAttribute = Author,
        Cover = Front,
        Labels = new(Brand: null, "Title", "Code"),
    };
}
