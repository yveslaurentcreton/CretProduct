using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class LaptopType
{
    public static ProductType Definition { get; } = new("laptop", "Laptop",
    [
        CommonAttributes.Processor,
        CommonAttributes.ProcessorCores,
        CommonAttributes.Memory,
        CommonAttributes.MemoryType,
        CommonAttributes.Storage,
        new ChoiceAttribute
        {
            Key = "storageType",
            Label = "Storage type",
            Group = AttributeGroups.Performance,
            Guidance = "Kind of the built-in storage. A PCIe or M.2 NVMe drive is NVMe SSD.",
            Choices =
            [
                new("SSD"), new("NVMe SSD", Broader: "SSD"), new("SATA SSD", Broader: "SSD"),
                new("HDD"), new("SSD and HDD"), new("eMMC"), new("UFS"),
            ],
        },
        CommonAttributes.ScreenSize,
        CommonAttributes.Resolution,
        CommonAttributes.PanelType,
        CommonAttributes.Brightness,
        CommonAttributes.RefreshRate,
        new YesNoAttribute
        {
            Key = "touchscreen",
            Label = "Touchscreen",
            Group = AttributeGroups.Screen,
            Guidance = "Whether the built-in screen responds to touch.",
        },
        new TextAttribute
        {
            Key = "graphics",
            Label = "Graphics processor",
            Group = AttributeGroups.Screen,
            Guidance = "Maker and name, such as Intel Iris Xe Graphics. With a separate graphics processor as well: that one. No memory size.",
        },
        CommonAttributes.Wifi,
        CommonAttributes.Bluetooth,
        CommonAttributes.UsbAPorts,
        CommonAttributes.UsbCPorts,
        CommonAttributes.Connector("thunderboltPorts", "Thunderbolt ports", "How many of the USB-C connectors support Thunderbolt."),
        CommonAttributes.HdmiPorts,
        new ChoiceAttribute
        {
            Key = "hdmiVersion",
            Label = "HDMI version",
            Group = AttributeGroups.Connections,
            Guidance = "Version of the HDMI output. 1.4b is 1.4, 2.0b is 2.0.",
            Choices = [new("1.4"), new("2.0"), new("2.1"), new("2.2")],
        },
        new YesNoAttribute
        {
            Key = "usbCVideo",
            Label = "Video over USB-C",
            Group = AttributeGroups.Connections,
            Guidance = "Whether a USB-C connector can drive an external screen: DisplayPort Alt Mode, USB4 with DisplayPort, or Thunderbolt. A page that calls it data only says no.",
        },
        CommonAttributes.EthernetPorts,
        CommonAttributes.AudioJack,
        new ChoiceAttribute
        {
            Key = "cardReader",
            Label = "Card reader",
            Group = AttributeGroups.Connections,
            Guidance = "Reader for memory cards. Not a smart card reader and not a SIM slot.",
            Choices = [new("None"), new("SD"), new("microSD")],
        },
        new ChoiceAttribute
        {
            Key = "keyboardLayout",
            Label = "Keyboard layout",
            Group = AttributeGroups.Keyboard,
            Guidance = "Layout of exactly this version. It differs per country version of the same model.",
            Choices = [new("AZERTY"), new("QWERTY"), new("QWERTZ")],
        },
        new ChoiceAttribute
        {
            Key = "keyboardLanguage",
            Label = "Keyboard language",
            Group = AttributeGroups.Keyboard,
            Guidance = "Country version or language of the keyboard of exactly this version.",
            Choices =
            [
                new("Belgian"), new("French"), new("Dutch"), new("German"), new("Swiss"), new("UK English"), new("Irish"),
                new("US English"), new("US International"), new("Spanish"), new("Italian"), new("Portuguese"), new("Danish"),
                new("Norwegian"), new("Swedish and Finnish"), new("Nordic"), new("Icelandic"), new("Polish"), new("Czech"),
                new("Slovak"), new("Hungarian"), new("Romanian"), new("Bulgarian"), new("Slovenian"), new("Croatian"),
                new("Estonian"), new("Latvian"), new("Lithuanian"), new("Greek"), new("Turkish"), new("Ukrainian"),
                new("Hebrew"), new("Arabic"), new("Canadian French"), new("Latin American Spanish"), new("Brazilian Portuguese"),
                new("Japanese"), new("Korean"),
            ],
        },
        new YesNoAttribute
        {
            Key = "numericKeypad",
            Label = "Numeric keypad",
            Group = AttributeGroups.Keyboard,
            Guidance = "Whether the keyboard has a separate numeric keypad.",
        },
        CommonAttributes.BatteryEnergy,
        new NumberAttribute
        {
            Key = "webcam",
            Label = "Webcam",
            Group = AttributeGroups.General,
            Guidance = "Resolution of the front camera in MP, not that of its video. Only when the page gives no MP: the lines, with unit p. HD is 720 p, Full HD is 1080 p, QHD is 1440 p.",
            Measure = Measure.Megapixels,
            Decimals = 1,
            Minimum = 0.3m,
            Maximum = 60,
        },
        CommonAttributes.Weight,
        CommonAttributes.OperatingSystem,
        CommonAttributes.Warranty,
        CommonAttributes.Color,
    ]);
}
