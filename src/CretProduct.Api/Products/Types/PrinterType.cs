using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class PrinterType
{
    public static ProductType Definition { get; } = new("printer", "Printer",
    [
        new ChoiceAttribute
        {
            Key = "printTechnology",
            Label = "Technology",
            Group = AttributeGroups.Printing,
            Guidance = "How the printer prints. An inkjet with refillable tanks is an ink tank.",
            Choices = [new("Laser"), new("LED"), new("Inkjet"), new("Ink tank", Broader: "Inkjet"), new("Thermal"), new("Dot matrix")],
        },
        Has("colorPrinting", "Prints in colour", AttributeGroups.Printing, "Whether the printer prints in colour."),
        Speed("printSpeedMono", "Speed in black", "Highest speed for A4 in black, in pages per minute."),
        Speed("printSpeedColor", "Speed in colour", "Highest speed for A4 in colour, in pages per minute."),
        new ResolutionAttribute
        {
            Key = "printResolution",
            Label = "Print resolution",
            Group = AttributeGroups.Printing,
            Guidance = "Highest print resolution in dots per inch, such as 1200 x 1200.",
            Dots = "dpi",
        },
        Has("scanner", "Scans", AttributeGroups.Printing, "Whether the device has a scanner. A page that describes it as a printer only says no."),
        Has("fax", "Faxes", AttributeGroups.Printing, "Whether the device has a fax. A page that lists its functions without a fax says no."),
        new ChoiceAttribute
        {
            Key = "paperSize",
            Label = "Largest paper",
            Group = AttributeGroups.Paper,
            Guidance = "Largest standard paper size that it prints on.",
            Choices = [new("A6"), new("A5"), new("A4"), new("A3"), new("A3+"), new("A2"), new("A1"), new("A0"), new("Labels")],
        },
        Has("duplexPrinting", "Prints on both sides", AttributeGroups.Paper, "Whether it prints on both sides by itself, without turning the paper by hand."),
        Has("documentFeeder", "Document feeder", AttributeGroups.Paper, "Whether it feeds a stack of originals to the scanner by itself. A printer without a scanner does not."),
        new NumberAttribute
        {
            Key = "paperCapacity",
            Label = "Paper capacity",
            Group = AttributeGroups.Paper,
            Guidance = "Sheets in the standard paper trays together, without the manual slot and without optional trays.",
            Measure = Measure.Sheets,
            Minimum = 1,
            Maximum = 10_000,
        },
        Has("wirelessNetwork", "Wireless network", AttributeGroups.Connections, "Whether it connects over Wi-Fi."),
        CommonAttributes.EthernetPorts,
        Has("mobilePrinting", "Prints from a phone", AttributeGroups.Connections, "Whether it supports AirPrint or Mopria."),
        CommonAttributes.Width,
        CommonAttributes.Height,
        CommonAttributes.Depth,
        CommonAttributes.Weight,
        CommonAttributes.Warranty,
        CommonAttributes.Color,
    ]);

    private static YesNoAttribute Has(string key, string label, string group, string guidance) => new() { Key = key, Label = label, Group = group, Guidance = guidance };

    private static NumberAttribute Speed(string key, string label, string guidance) => new()
    {
        Key = key,
        Label = label,
        Group = AttributeGroups.Printing,
        Guidance = guidance,
        Measure = Measure.PagesPerMinute,
        Decimals = 1,
        Minimum = 0.5m,
        Maximum = 200,
    };
}
