using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class MonitorType
{
    public static ProductType Definition { get; } = new("monitor", "Monitor",
    [
        CommonAttributes.ScreenSize,
        CommonAttributes.Resolution,
        new ChoiceAttribute
        {
            Key = "aspectRatio",
            Label = "Aspect ratio",
            Group = AttributeGroups.Screen,
            Guidance = "Width to height of the screen.",
            Choices = [new("16:9"), new("16:10"), new("21:9"), new("32:9"), new("3:2"), new("4:3"), new("5:4"), new("1:1")],
        },
        CommonAttributes.PanelType,
        CommonAttributes.Brightness,
        new NumberAttribute
        {
            Key = "contrast",
            Label = "Contrast (to 1)",
            Group = AttributeGroups.Screen,
            Guidance = "Static contrast: 1000 for 1000:1. Not the dynamic one.",
            Minimum = 100,
            Maximum = 10_000_000,
        },
        CommonAttributes.RefreshRate,
        new NumberAttribute
        {
            Key = "responseTime",
            Label = "Response time",
            Group = AttributeGroups.Screen,
            Guidance = "Grey-to-grey response time; the shortest one that the maker states.",
            Measure = Measure.Milliseconds,
            Decimals = 2,
            Minimum = 0.01m,
            Maximum = 50,
        },
        Has("curved", "Curved", AttributeGroups.Screen, "Whether the screen is curved."),
        CommonAttributes.HdmiPorts,
        CommonAttributes.Connector("displayPorts", "DisplayPort inputs", "Number of DisplayPort inputs of any size, without USB-C and without an output for a second screen."),
        CommonAttributes.UsbCPorts,
        new NumberAttribute
        {
            Key = "usbCPower",
            Label = "Power over USB-C",
            Group = AttributeGroups.Connections,
            Guidance = "Highest power with which the monitor charges a laptop over USB-C.",
            Measure = Measure.Power,
            Minimum = 5,
            Maximum = 240,
        },
        CommonAttributes.UsbAPorts,
        CommonAttributes.EthernetPorts,
        Has("speakers", "Speakers", AttributeGroups.Connections, "Whether the monitor has built-in speakers."),
        Has("heightAdjustment", "Height adjustment", AttributeGroups.Stand, "Whether the stand can be moved up and down."),
        Has("pivot", "Rotates to portrait", AttributeGroups.Stand, "Whether the screen can be turned upright on its stand."),
        new ChoiceAttribute
        {
            Key = "vesaMount",
            Label = "VESA mount",
            Group = AttributeGroups.Stand,
            Guidance = "Distance between the mounting holes in millimetres.",
            Choices = [new("None"), new("75 x 75"), new("100 x 100"), new("200 x 100"), new("200 x 200")],
        },
        new ChoiceAttribute
        {
            Key = "energyClass",
            Label = "Energy class",
            Group = AttributeGroups.General,
            Guidance = "Class on the EU energy label since 2021, in normal use (SDR).",
            Choices = [new("A"), new("B"), new("C"), new("D"), new("E"), new("F"), new("G")],
        },
        CommonAttributes.Weight,
        CommonAttributes.Warranty,
        CommonAttributes.Color,
    ]);

    private static YesNoAttribute Has(string key, string label, string group, string guidance) => new() { Key = key, Label = label, Group = group, Guidance = guidance };
}
