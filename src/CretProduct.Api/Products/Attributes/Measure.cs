using System.Collections.Frozen;
using System.Globalization;

namespace Api.Products.Attributes;

internal sealed class Measure
{
    private readonly FrozenDictionary<string, Func<decimal, decimal>> _conversions;

    private Measure(string unit, params (string Unit, Func<decimal, decimal> Convert)[] conversions)
    {
        Unit = unit;
        AcceptedUnits = [.. conversions.Select(conversion => conversion.Unit).Prepend(unit).Distinct()];
        _conversions = conversions
            .Append((Unit: unit, Convert: value => value))
            .DistinctBy(conversion => conversion.Unit)
            .ToFrozenDictionary(conversion => conversion.Unit, conversion => conversion.Convert, StringComparer.OrdinalIgnoreCase);
    }

    public static Measure Memory { get; } = new("GB", ("MB", megabytes => megabytes / 1024));

    // Drives are sold in decimal sizes; some pages write 1 TB as 1024 GB.
    public static Measure Storage { get; } = new("GB", ("GB", DecimalGigabytes), ("TB", terabytes => terabytes * 1000));

    public static Measure Length { get; } = new("inch", ("cm", Rounded(1 / 2.54m)), ("mm", Rounded(1 / 25.4m)));

    public static Measure Millimetres { get; } = new("mm", ("cm", centimetres => centimetres * 10), ("inch", Rounded(25.4m)));

    public static Measure Weight { get; } =
        new("kg", ("g", grams => grams / 1000), ("lb", Rounded(0.45359237m)), ("oz", Rounded(0.028349523m)));

    public static Measure Brightness { get; } = new("nits", ("cd/m2", candelas => candelas));

    public static Measure Frequency { get; } = new("Hz");

    public static Measure Milliseconds { get; } = new("ms");

    public static Measure Energy { get; } = new("Wh");

    public static Measure Charge { get; } = new("mAh");

    public static Measure Power { get; } = new("W");

    public static Measure Minutes { get; } = new("min", ("hours", hours => hours * 60));

    public static Measure Months { get; } = new("months", ("years", years => years * 12));

    // 720p, 1080p and so on name the lines of a 16:9 picture.
    public static Measure Megapixels { get; } = new("MP", ("p", lines => lines * lines * 16 / 9 / 1_000_000));

    public static Measure PagesPerMinute { get; } = new("ppm");

    public static Measure Sheets { get; } = new("sheets");

    public string Unit { get; }

    public IReadOnlyList<string> AcceptedUnits { get; }

    public decimal? Convert(decimal value, string? unit) =>
        _conversions.TryGetValue(string.IsNullOrWhiteSpace(unit) ? Unit : unit.Trim(), out var convert) ? convert(value) : null;

    // 4.6 lb is about 2.1 kg and not 2.087 kg: a converted value has as many digits as the page gave.
    private static Func<decimal, decimal> Rounded(decimal factor) => value =>
    {
        var converted = value * factor;
        var digits = Math.Max(2, value.ToString("G29", CultureInfo.InvariantCulture).Count(char.IsAsciiDigit));
        var decimals = digits - 1 - (int)Math.Floor(Math.Log10((double)Math.Max(converted, 0.0001m)));
        return decimal.Round(converted, Math.Clamp(decimals, 0, 6), MidpointRounding.AwayFromZero);
    };

    private static decimal DecimalGigabytes(decimal gigabytes) =>
        gigabytes >= 1024 && gigabytes % 1024 == 0 ? gigabytes / 1024 * 1000 : gigabytes;
}
