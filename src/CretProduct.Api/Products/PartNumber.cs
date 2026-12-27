namespace Api.Products;

// A maker's type number (MPN) without what pages write differently: case, spaces and dashes.
internal static class PartNumber
{
    // What follows # or / names the country version ("AB12CD#ABB", "MX2Y3FN/A").
    private static readonly char[] VersionSeparators = ['#', '/'];

    public static string Normalize(string partNumber) => string.Concat(partNumber.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();

    // Whether both name the same product, also when one of them leaves out the country version.
    public static bool Match(string left, string right)
    {
        var normalizedLeft = Normalize(left);
        var normalizedRight = Normalize(right);
        return normalizedLeft.Length > 0 && normalizedRight.Length > 0
            && (normalizedLeft == normalizedRight
                || normalizedLeft == Normalize(WithoutVersion(right))
                || normalizedRight == Normalize(WithoutVersion(left)));
    }

    public static string WithoutVersion(string partNumber)
    {
        var separator = partNumber.IndexOfAny(VersionSeparators);
        return separator < 0 ? partNumber : partNumber[..separator];
    }
}
