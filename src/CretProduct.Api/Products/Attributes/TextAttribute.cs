using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Api.Products.Attributes;

internal sealed partial class TextAttribute : AttributeDefinition
{
    private const int MaximumLength = 120;

    private static readonly FrozenSet<string> NoValue =
        FrozenSet.ToFrozenSet(["-", "n/a", "na", "none", "unknown", "not specified", "not available"], StringComparer.OrdinalIgnoreCase);

    public override AttributeForm Form => AttributeForm.Text;

    public override JsonObject ValueSchema() => new() { ["type"] = "string" };

    public override JsonValue? Normalize(JsonElement value, string? unit)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = WhiteSpace().Replace(TradeMarks().Replace(value.GetString()!, " "), " ").Trim();
        return text.Length is 0 or > MaximumLength || NoValue.Contains(text) ? null : JsonValue.Create(text);
    }

    // "Silver" and "Natural Silver" agree: pages shorten names, and a longer text is as often noise as detail.
    public override Agreement Compare(JsonValue left, JsonValue right)
    {
        var leftWords = WordsOf(left);
        var rightWords = WordsOf(right);
        return leftWords.IsSubsetOf(rightWords) || rightWords.IsSubsetOf(leftWords) ? Agreement.Same : Agreement.Different;
    }

    private static HashSet<string> WordsOf(JsonValue value) =>
        Words().Matches(value.GetValue<string>().ToUpperInvariant()).Select(word => word.Value).ToHashSet();

    [GeneratedRegex(@"[®™©]|\((R|TM|C)\)", RegexOptions.IgnoreCase)]
    private static partial Regex TradeMarks();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();
}
