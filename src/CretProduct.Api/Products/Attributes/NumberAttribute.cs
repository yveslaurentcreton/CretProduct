using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Products.Attributes;

internal sealed class NumberAttribute : AttributeDefinition
{
    // Null for a plain number, such as a count.
    public Measure? Measure { get; init; }

    public int Decimals { get; init; }

    public required decimal Minimum { get; init; }

    public required decimal Maximum { get; init; }

    // The part by which two measurements of the same thing may differ, such as 0.01 for 88.4 and 88.5 mm.
    public decimal Tolerance { get; init; }

    public override AttributeForm Form => AttributeForm.Number;

    public override string? Unit => Measure?.Unit;

    public override IReadOnlyList<string> AcceptedUnits => Measure?.AcceptedUnits ?? [];

    public override JsonObject ValueSchema() => new() { ["type"] = "number" };

    public override JsonValue? Normalize(JsonElement value, string? unit)
    {
        if (ReadNumber(value) is not { } number || Convert(number, unit) is not { } converted)
        {
            return null;
        }

        var rounded = WithoutTrailingZeros(decimal.Round(converted, Decimals, MidpointRounding.AwayFromZero));
        return rounded < Minimum || rounded > Maximum ? null : JsonValue.Create(rounded);
    }

    // At the coarser precision of the two: 17 and 17.3 agree, 13.3 and 13.6 do not. Sizes are cut off as often as
    // rounded: a 15.6 inch screen is sold as 15 inch.
    public override Agreement Compare(JsonValue left, JsonValue right)
    {
        var leftNumber = left.GetValue<decimal>();
        var rightNumber = right.GetValue<decimal>();
        if (Math.Abs(leftNumber - rightNumber) <= Tolerance * Math.Max(leftNumber, rightNumber))
        {
            return Agreement.Same;
        }

        var (coarse, fine) = leftNumber.Scale < rightNumber.Scale ? (leftNumber, rightNumber) : (rightNumber, leftNumber);
        if (coarse.Scale == fine.Scale || !IsShortFor(coarse, fine))
        {
            return Agreement.Different;
        }

        return coarse == leftNumber ? Agreement.LessSpecific : Agreement.MoreSpecific;
    }

    private static bool IsShortFor(decimal coarse, decimal fine) =>
        coarse == decimal.Round(fine, coarse.Scale, MidpointRounding.AwayFromZero)
        || coarse == decimal.Round(fine, coarse.Scale, MidpointRounding.ToZero);

    private static decimal? ReadNumber(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
        JsonValueKind.String when decimal.TryParse(value.GetString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) => number,
        _ => null,
    };

    private decimal? Convert(decimal number, string? unit) => Measure is null ? number : Measure.Convert(number, unit);

    private static decimal WithoutTrailingZeros(decimal number) =>
        decimal.Parse(number.ToString("G29", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
}
