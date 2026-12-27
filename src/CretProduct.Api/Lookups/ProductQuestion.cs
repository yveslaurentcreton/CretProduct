using System.Text.RegularExpressions;
using Api.Products;

namespace Api.Lookups;

// What someone asked. Ean is set when the text is a barcode. Key is the same for the same question written differently.
internal sealed partial record ProductQuestion(string Text, string? Ean, string Key)
{
    public const int MaximumLength = 200;

    public static ProductQuestion? Read(string text)
    {
        var question = WhiteSpace().Replace(text, " ").Trim();
        var digits = question.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal);
        if (Barcode.Normalize(digits) is { } ean)
        {
            return new ProductQuestion(digits, ean, ean);
        }

        // A barcode with a wrong digit would only cost a search. Type numbers of eight digits do exist.
        var isMistyped = Barcode.HasBarcodeLength(question) && question.Length > 8;
        return question.Length == 0 || isMistyped ? null : new ProductQuestion(question, null, question.ToUpperInvariant());
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();
}
