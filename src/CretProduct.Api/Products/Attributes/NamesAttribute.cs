using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Api.Products.Attributes;

// Several names in one text, separated by commas, such as the authors of a book or the languages of a film.
internal sealed partial class NamesAttribute : AttributeDefinition
{
    private const int MaximumLength = 400;
    private const string Separator = ", ";

    private static readonly FrozenSet<string> NoName = FrozenSet.ToFrozenSet(["-", "n/a", "none", "unknown", "various"], StringComparer.OrdinalIgnoreCase);

    // A page may name a few out of many, such as the best-known actors. Two such pages agree when they share a name.
    public bool IsSelection { get; init; }

    public override AttributeForm Form => AttributeForm.Text;

    public override JsonObject ValueSchema() => new() { ["type"] = "string" };

    public override JsonValue? Normalize(JsonElement value, string? unit)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var names = value.GetString()!.Split(',', ';')
            .Select(name => WhiteSpace().Replace(name, " ").Trim())
            .Where(name => name.Length > 0 && !NoName.Contains(name))
            .Distinct(StringComparer.OrdinalIgnoreCase);
        var text = string.Join(Separator, names);
        return text.Length is 0 or > MaximumLength ? null : JsonValue.Create(text);
    }

    public override Agreement Compare(JsonValue left, JsonValue right)
    {
        var leftNames = NamesOf(left);
        var rightNames = NamesOf(right);
        var shared = leftNames.Count(name => rightNames.Exists(other => IsSameName(name, other)));
        if (IsSelection)
        {
            return shared > 0 ? Agreement.Same : Agreement.Different;
        }

        if (shared < Math.Min(leftNames.Count, rightNames.Count))
        {
            return Agreement.Different;
        }

        return leftNames.Count.CompareTo(rightNames.Count) switch
        {
            0 => Agreement.Same,
            > 0 => Agreement.MoreSpecific,
            _ => Agreement.LessSpecific,
        };
    }

    // "R. Sample" and "Robin Sample" are the same: a page may leave out what another one writes in full.
    private static bool IsSameName(HashSet<string> left, HashSet<string> right) => left.IsSubsetOf(right) || right.IsSubsetOf(left);

    private static List<HashSet<string>> NamesOf(JsonValue value) => [.. value.GetValue<string>().Split(Separator).Select(WordsOf)];

    // Without accents, and without initials as long as something else remains.
    private static HashSet<string> WordsOf(string name)
    {
        var letters = name.Normalize(NormalizationForm.FormD).Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark);
        var words = Words().Matches(string.Concat(letters).ToUpperInvariant()).Select(word => word.Value).ToHashSet();
        var withoutInitials = words.Where(word => word.Length > 1).ToHashSet();
        return withoutInitials.Count > 0 ? withoutInitials : words;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();
}
