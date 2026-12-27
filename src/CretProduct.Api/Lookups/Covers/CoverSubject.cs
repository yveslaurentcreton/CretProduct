using Api.Lookups.Evidence;
using Api.Products;
using Api.Products.Types;

namespace Api.Lookups.Covers;

// The copy whose cover is wanted. What is not known is null.
internal sealed record CoverSubject
{
    public required string Title { get; init; }

    public required string? Platform { get; init; }

    public required string? Region { get; init; }

    public required string? Edition { get; init; }

    public required string? BoxLanguage { get; init; }

    public required string? AgeRating { get; init; }

    public static CoverSubject Of(Product product, Verdict verdict)
    {
        var region = verdict.TextOf(GameType.Region);
        var language = verdict.TextOf(GameType.BoxLanguage);
        var rating = verdict.TextOf(GameType.AgeRating);
        return new CoverSubject
        {
            Title = product.Model,
            Platform = verdict.TextOf(GameType.Platform),
            Region = region,
            Edition = verdict.TextOf(GameType.Edition),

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
