using Api.Products.Attributes;

namespace Api.Products.Types;

// For everything without a list of its own.
internal static class GeneralType
{
    public static ProductType Definition { get; } = new("general", "Other",
    [
        new ChoiceAttribute
        {
            Key = "connection",
            Label = "Connection",
            Group = AttributeGroups.Connections,
            Guidance = "How the product connects to another device.",
            Choices = [new("Wired"), new("Wireless"), new("Wired and wireless"), new("None")],
        },
        new ChoiceAttribute
        {
            Key = "powerSource",
            Label = "Power source",
            Group = AttributeGroups.Battery,
            Guidance = "What the product runs on in normal use.",
            Choices =
            [
                new("Mains"), new("Built-in battery"), new("Replaceable batteries"), new("USB"), new("Network cable (PoE)"), new("None"),
            ],
        },
        CommonAttributes.Width,
        CommonAttributes.Height,
        CommonAttributes.Depth,
        CommonAttributes.Weight,
        CommonAttributes.Color,
        CommonAttributes.Warranty,
    ]);
}
