using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class SmartphoneType
{
    public static ProductType Definition { get; } = new("smartphone", "Smartphone",
    [
        CommonAttributes.Processor,
        CommonAttributes.Memory,
        CommonAttributes.Storage,
        new YesNoAttribute
        {
            Key = "memoryCardSlot",
            Label = "Memory card slot",
            Group = AttributeGroups.Performance,
            Guidance = "Whether the storage can be extended with a microSD card.",
        },
        CommonAttributes.ScreenSize,
        CommonAttributes.Resolution,
        CommonAttributes.PanelType,
        CommonAttributes.RefreshRate,
        new NumberAttribute
        {
            Key = "peakBrightness",
            Label = "Peak brightness",
            Group = AttributeGroups.Screen,
            Guidance = "Highest peak brightness that the maker states.",
            Measure = Measure.Brightness,
            Minimum = 100,
            Maximum = 10_000,
        },
        CommonAttributes.MainCamera,
        CommonAttributes.Camera("ultraWideCamera", "Ultra-wide camera", "Resolution of the rear ultra-wide camera."),
        CommonAttributes.Camera("telephotoCamera", "Telephoto camera", "Resolution of the rear telephoto camera; the highest one when there are several."),
        CommonAttributes.FrontCamera,
        CommonAttributes.MobileNetwork,
        new ChoiceAttribute
        {
            Key = "sim",
            Label = "SIM",
            Group = AttributeGroups.Connections,
            Guidance = "Which SIM cards this version takes.",
            Choices = [new("SIM"), new("Two SIMs"), new("SIM and eSIM"), new("Two SIMs and eSIM"), new("Only eSIM")],
        },
        CommonAttributes.Wifi,
        CommonAttributes.Bluetooth,
        new YesNoAttribute
        {
            Key = "nfc",
            Label = "NFC",
            Group = AttributeGroups.Connections,
            Guidance = "Whether the phone has NFC, as needed to pay with it.",
        },
        CommonAttributes.UsbConnector,
        CommonAttributes.AudioJack,
        CommonAttributes.BatteryCapacity,
        new NumberAttribute
        {
            Key = "chargingPower",
            Label = "Charging power",
            Group = AttributeGroups.Battery,
            Guidance = "Highest power for charging with a cable.",
            Measure = Measure.Power,
            Minimum = 5,
            Maximum = 400,
        },
        new YesNoAttribute
        {
            Key = "wirelessCharging",
            Label = "Wireless charging",
            Group = AttributeGroups.Battery,
            Guidance = "Whether the phone can be charged without a cable.",
        },
        new ChoiceAttribute
        {
            Key = "waterResistance",
            Label = "Water resistance",
            Group = AttributeGroups.General,
            Guidance = "IP rating against dust and water; the highest one when there are several.",
            Choices =
            [
                new("None"), new("IP52"), new("IP53"), new("IP54"), new("IP55"), new("IP57"), new("IP58"), new("IP64"),
                new("IP65"), new("IP66"), new("IP67"), new("IP68"), new("IP69"), new("IP69K"),
            ],
        },
        CommonAttributes.Weight,
        CommonAttributes.OperatingSystem,
        CommonAttributes.Warranty,
        CommonAttributes.Color,
    ]);
}
