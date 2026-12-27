using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Api.Products.Attributes;

internal sealed partial class ResolutionAttribute : AttributeDefinition
{
    public required string Dots { get; init; }

    public override AttributeForm Form => AttributeForm.Resolution;

    public override string? Unit => Dots;

    public override JsonObject ValueSchema() => new() { ["type"] = "string" };

    // The larger side first, so a phone and a laptop read the same way.
    public override JsonValue? Normalize(JsonElement value, string? unit)
    {
        if (value.ValueKind != JsonValueKind.String || Sides().Match(value.GetString()!) is not { Success: true } match)
        {
            return null;
        }

        var first = int.Parse(match.Groups[1].ValueSpan, CultureInfo.InvariantCulture);
        var second = int.Parse(match.Groups[2].ValueSpan, CultureInfo.InvariantCulture);
        return JsonValue.Create($"{Math.Max(first, second)} x {Math.Min(first, second)}");
    }

    public override Agreement Compare(JsonValue left, JsonValue right) =>
        left.GetValue<string>() == right.GetValue<string>() ? Agreement.Same : Agreement.Different;

    [GeneratedRegex(@"(?<!\d)(\d{3,5})\s*(?:px|pixels)?\s*[x×*]\s*(\d{3,5})(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex Sides();
}
