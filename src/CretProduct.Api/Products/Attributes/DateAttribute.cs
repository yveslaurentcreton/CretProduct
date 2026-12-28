using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Products.Attributes;

// A day, a month or a year, because a page may give no more than the year: 2007-11-16, 2007-11 or 2007.
internal sealed class DateAttribute : AttributeDefinition
{
    private const int LatestYear = 2100;

    private static readonly string[] Notations = ["yyyy-MM-dd", "yyyy-MM", "yyyy"];

    public int EarliestYear { get; init; } = 1950;

    public override AttributeForm Form => AttributeForm.Date;

    public override JsonObject ValueSchema() => new() { ["type"] = "string" };

    public override JsonValue? Normalize(JsonElement value, string? unit)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString()!.Trim();
        return DateOnly.TryParseExact(text, Notations, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) && date.Year >= EarliestYear && date.Year <= LatestYear
            ? JsonValue.Create(text)
            : null;
    }

    public override Agreement Compare(JsonValue left, JsonValue right)
    {
        var leftDate = left.GetValue<string>();
        var rightDate = right.GetValue<string>();
        if (leftDate == rightDate)
        {
            return Agreement.Same;
        }

        if (leftDate.StartsWith(rightDate, StringComparison.Ordinal))
        {
            return Agreement.MoreSpecific;
        }

        return rightDate.StartsWith(leftDate, StringComparison.Ordinal) ? Agreement.LessSpecific : Agreement.Different;
    }
}
