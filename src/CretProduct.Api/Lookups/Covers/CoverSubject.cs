using Api.Lookups.Evidence;
using Api.Products;
using Api.Products.Types;

namespace Api.Lookups.Covers;

// The copy whose cover is wanted. What is not known, or does not exist for its type, is null.
internal sealed record CoverSubject
{
    public required string Title { get; init; }

    public string? By { get; init; }

    public string? Platform { get; init; }

    public string? Medium { get; init; }

    public string? Season { get; init; }

    public string? Region { get; init; }

    public string? Edition { get; init; }

    public string? Publisher { get; init; }

    public string? Language { get; init; }

    public string? BoxLanguage { get; init; }

    public string? AgeRating { get; init; }

    public static CoverSubject Of(Product product, Verdict verdict)
    {
        var region = verdict.TextOf(GameType.Region);
        var language = verdict.TextOf(GameType.BoxLanguage);
        var rating = verdict.TextOf(GameType.AgeRating);
        return new CoverSubject
        {
            Title = product.Model,
            By = verdict.TextOf(MusicType.Artist) ?? verdict.TextOf(BookType.Author),
            Platform = verdict.TextOf(GameType.Platform),
            Medium = verdict.TextOf(CollectibleAttributes.Medium),
            Season = verdict.TextOf(FilmType.Season),
            Region = region,
            Edition = verdict.TextOf(GameType.Edition),
            Publisher = product.Type == BookType.Key ? verdict.TextOf(BookType.Publisher) : null,
            Language = verdict.TextOf(BookType.Language),

            // The front of such a box is in English, with the other languages on the back.
            BoxLanguage = language == GameType.SeveralLanguages ? null : language,
            AgeRating = rating is not null && Fits(rating, region) ? rating : null,
        };
    }

    // A page may name the label of another region. The right cover would then look like another version.
    private static bool Fits(string rating, string? region) => region switch
    {
        "NTSC-U" => rating.StartsWith("ESRB", StringComparison.Ordinal),
        "NTSC-J" => rating.StartsWith("CERO", StringComparison.Ordinal),
        "PAL" => !rating.StartsWith("ESRB", StringComparison.Ordinal) && !rating.StartsWith("CERO", StringComparison.Ordinal),
        _ => true,
    };
}
