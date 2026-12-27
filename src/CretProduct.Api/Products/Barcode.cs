namespace Api.Products;

// EAN-8, UPC-A, EAN-13 and GTIN-14, written as 13 digits, or 14 when the packaging digit is not 0.
internal static class Barcode
{
    public static bool HasBarcodeLength(ReadOnlySpan<char> text) => text.Length is 8 or 12 or 13 or 14 && !text.ContainsAnyExceptInRange('0', '9');

    public static string? Normalize(ReadOnlySpan<char> digits)
    {
        if (!HasBarcodeLength(digits) || !HasValidCheckDigit(digits))
        {
            return null;
        }

        return digits.TrimStart('0').ToString().PadLeft(13, '0');
    }

    // GS1 modulo 10: weights 3, 1, 3, … from the digit left of the check digit.
    private static bool HasValidCheckDigit(ReadOnlySpan<char> digits)
    {
        var sum = 0;
        var weight = 3;
        for (var i = digits.Length - 2; i >= 0; i--)
        {
            sum += (digits[i] - '0') * weight;
            weight = 4 - weight;
        }

        return (10 - (sum % 10)) % 10 == digits[^1] - '0';
    }
}
