using Api.Products.Attributes;

namespace Api.Products.Types;

// The attributes that several product types share, so a tablet and a laptop have the same line for the same thing.
internal static class CommonAttributes
{
    public static AttributeDefinition Processor { get; } = new TextAttribute
    {
        Key = "processor",
        Label = "Processor",
        Group = AttributeGroups.Performance,
        Guidance = "Maker, family and number, such as Intel Core i5-1334U. No clock speed and no number of cores.",
    };

    public static AttributeDefinition ProcessorCores { get; } = new NumberAttribute
    {
        Key = "processorCores",
        Label = "Processor cores",
        Group = AttributeGroups.Performance,
        Guidance = "Total number of processor cores, performance and efficiency cores together. Not threads.",
        Minimum = 1,
        Maximum = 256,
    };

    public static AttributeDefinition Memory { get; } = new NumberAttribute
    {
        Key = "memory",
        Label = "Memory",
        Group = AttributeGroups.Performance,
        Guidance = "Installed working memory (RAM) as sold, not the maximum.",
        Measure = Measure.Memory,
        Decimals = 1,
        Minimum = 0.5m,
        Maximum = 1024,
    };

    public static AttributeDefinition MemoryType { get; } = new ChoiceAttribute
    {
        Key = "memoryType",
        Label = "Memory type",
        Group = AttributeGroups.Performance,
        Guidance = "Standard of the working memory, without its speed.",
        Choices = [new("DDR3"), new("DDR3L"), new("LPDDR3"), new("DDR4"), new("LPDDR4"), new("LPDDR4X"), new("DDR5"), new("LPDDR5"), new("LPDDR5X")],
    };

    public static AttributeDefinition Storage { get; } = new NumberAttribute
    {
        Key = "storage",
        Label = "Storage",
        Group = AttributeGroups.Performance,
        Guidance = "Total built-in storage as sold.",
        Measure = Measure.Storage,
        Minimum = 1,
        Maximum = 64_000,
    };

    public static AttributeDefinition ScreenSize { get; } = new NumberAttribute
    {
        Key = "screenSize",
        Label = "Screen size",
        Group = AttributeGroups.Screen,
        Guidance = "Diagonal of the screen.",
        Measure = Measure.Length,
        Decimals = 1,
        Minimum = 1,
        Maximum = 120,
    };

    public static AttributeDefinition Resolution { get; } = new ResolutionAttribute
    {
        Key = "resolution",
        Label = "Resolution",
        Group = AttributeGroups.Screen,
        Guidance = "Width and height of the screen in pixels, such as 1920 x 1080.",
        Dots = "pixels",
    };

    public static AttributeDefinition PanelType { get; } = new ChoiceAttribute
    {
        Key = "panelType",
        Label = "Panel type",
        Group = AttributeGroups.Screen,
        Guidance = "Technology of the panel. LED or WLED names the backlight, not the panel: then choose LCD unless the page also names the panel.",
        Choices = [new("LCD"), new("IPS", Broader: "LCD"), new("VA", Broader: "LCD"), new("TN", Broader: "LCD"), new("OLED"), new("AMOLED", Broader: "OLED")],
    };

    public static AttributeDefinition Brightness { get; } = new NumberAttribute
    {
        Key = "brightness",
        Label = "Brightness",
        Group = AttributeGroups.Screen,
        Guidance = "Typical brightness of the screen in normal use, not the HDR peak.",
        Measure = Measure.Brightness,
        Minimum = 50,
        Maximum = 10_000,
    };

    public static AttributeDefinition RefreshRate { get; } = new NumberAttribute
    {
        Key = "refreshRate",
        Label = "Refresh rate",
        Group = AttributeGroups.Screen,
        Guidance = "Highest refresh rate of the screen.",
        Measure = Measure.Frequency,
        Minimum = 24,
        Maximum = 1000,
    };

    public static AttributeDefinition MainCamera { get; } = Camera("mainCamera", "Main camera", "Resolution of the main rear camera.");

    public static AttributeDefinition FrontCamera { get; } = Camera("frontCamera", "Front camera", "Resolution of the front camera.");

    public static AttributeDefinition MobileNetwork { get; } = new ChoiceAttribute
    {
        Key = "mobileNetwork",
        Label = "Mobile network",
        Group = AttributeGroups.Connections,
        Guidance = "Fastest mobile network of exactly this version. None for a version without a modem.",
        Choices = [new("None"), new("3G"), new("4G"), new("5G")],
    };

    public static AttributeDefinition UsbConnector { get; } = new ChoiceAttribute
    {
        Key = "usbConnector",
        Label = "Charging connector",
        Group = AttributeGroups.Connections,
        Guidance = "Connector for charging and data.",
        Choices = [new("USB-C"), new("Lightning"), new("Micro-USB")],
    };

    public static AttributeDefinition AudioJack { get; } = new YesNoAttribute
    {
        Key = "audioJack",
        Label = "Audio jack",
        Group = AttributeGroups.Connections,
        Guidance = "Whether there is a 3.5 mm connector for a headphone or headset.",
    };

    public static AttributeDefinition UsbAPorts { get; } = Connector("usbAPorts", "USB-A ports", "Number of USB-A connectors.");

    public static AttributeDefinition UsbCPorts { get; } =
        Connector("usbCPorts", "USB-C ports", "Number of USB-C connectors, those with USB4 or Thunderbolt included.");

    public static AttributeDefinition HdmiPorts { get; } = Connector("hdmiPorts", "HDMI ports", "Number of HDMI connectors of any size.");

    public static AttributeDefinition EthernetPorts { get; } =
        Connector("ethernetPorts", "Ethernet ports", "Number of wired network connectors (RJ-45).");

    public static AttributeDefinition Wifi { get; } = new ChoiceAttribute
    {
        Key = "wifi",
        Label = "Wi-Fi",
        Group = AttributeGroups.Connections,
        Guidance = "802.11n is Wi-Fi 4, 802.11ac is Wi-Fi 5, 802.11ax is Wi-Fi 6, 802.11ax with the 6 GHz band is Wi-Fi 6E, 802.11be is Wi-Fi 7.",
        Choices = [new("Wi-Fi 4"), new("Wi-Fi 5"), new("Wi-Fi 6"), new("Wi-Fi 6E"), new("Wi-Fi 7")],
    };

    public static AttributeDefinition Bluetooth { get; } = new ChoiceAttribute
    {
        Key = "bluetooth",
        Label = "Bluetooth",
        Group = AttributeGroups.Connections,
        Guidance = "Bluetooth version. Choose 5 or 6 without a decimal only when the page gives none.",
        Choices =
        [
            new("4.0"), new("4.1"), new("4.2"),
            new("5"), new("5.0", Broader: "5"), new("5.1", Broader: "5"), new("5.2", Broader: "5"), new("5.3", Broader: "5"), new("5.4", Broader: "5"),
            new("6"), new("6.0", Broader: "6"), new("6.1", Broader: "6"), new("6.2", Broader: "6"),
        ],
    };

    public static AttributeDefinition BatteryEnergy { get; } = new NumberAttribute
    {
        Key = "batteryEnergy",
        Label = "Battery energy",
        Group = AttributeGroups.Battery,
        Guidance = "Capacity of the battery in watt-hours, not the hours it lasts.",
        Measure = Measure.Energy,
        Decimals = 1,
        Minimum = 1,
        Maximum = 200,
    };

    public static AttributeDefinition BatteryCapacity { get; } = new NumberAttribute
    {
        Key = "batteryCapacity",
        Label = "Battery capacity",
        Group = AttributeGroups.Battery,
        Guidance = "Capacity of the battery in mAh. The typical value when the page gives a typical and a minimum one.",
        Measure = Measure.Charge,
        Minimum = 500,
        Maximum = 50_000,
    };

    public static AttributeDefinition OperatingSystem { get; } = new ChoiceAttribute
    {
        Key = "operatingSystem",
        Label = "Operating system",
        Group = AttributeGroups.General,
        Guidance = "Operating system as sold, without a version of macOS, ChromeOS, Android, iOS or iPadOS.",
        Choices =
        [
            new("Windows 11"), new("Windows 11 Home", Broader: "Windows 11"), new("Windows 11 Home in S mode", Broader: "Windows 11 Home"),
            new("Windows 11 Pro", Broader: "Windows 11"), new("Windows 11 Pro Education", Broader: "Windows 11 Pro"),
            new("Windows 10"), new("Windows 10 Home", Broader: "Windows 10"), new("Windows 10 Pro", Broader: "Windows 10"),
            new("macOS"), new("ChromeOS"), new("Linux"), new("FreeDOS"), new("No operating system"),
            new("Android"), new("iOS"), new("iPadOS"),
        ],
    };

    public static AttributeDefinition Weight { get; } = new NumberAttribute
    {
        Key = "weight",
        Label = "Weight",
        Group = AttributeGroups.General,
        Guidance = "Weight of the product itself, with its stand if it has one. Not of the package.",
        Measure = Measure.Weight,
        Decimals = 3,
        Minimum = 0.001m,
        Maximum = 200,
        Tolerance = 0.01m,
    };

    public static AttributeDefinition Width { get; } = Side("width", "Width");

    public static AttributeDefinition Height { get; } = Side("height", "Height");

    public static AttributeDefinition Depth { get; } = Side("depth", "Depth");

    public static AttributeDefinition Warranty { get; } = new NumberAttribute
    {
        Key = "warranty",
        Label = "Warranty",
        Group = AttributeGroups.General,
        Guidance = "The maker's standard warranty, without paid extensions.",
        Measure = Measure.Months,
        Minimum = 1,
        Maximum = 240,
    };

    public static AttributeDefinition Color { get; } = new TextAttribute
    {
        Key = "color",
        Label = "Colour",
        Group = AttributeGroups.General,
        Guidance = "The maker's own name for the colour, in English. Skip pages that only give a general colour, unless every page does.",
    };

    public static NumberAttribute Connector(string key, string label, string guidance) => new()
    {
        Key = key,
        Label = label,
        Group = AttributeGroups.Connections,
        Guidance = guidance + " 0 only when the page lists all connectors and this is not one of them.",
        Minimum = 0,
        Maximum = 20,
    };

    public static NumberAttribute Camera(string key, string label, string guidance) => new()
    {
        Key = key,
        Label = label,
        Group = AttributeGroups.Camera,
        Guidance = guidance,
        Measure = Measure.Megapixels,
        Decimals = 1,
        Minimum = 0.3m,
        Maximum = 250,
    };

    private static NumberAttribute Side(string key, string label) => new()
    {
        Key = key,
        Label = label,
        Group = AttributeGroups.General,
        Guidance = label + " of the product itself, with its stand if it has one. Not of the package.",
        Measure = Measure.Millimetres,
        Decimals = 1,
        Minimum = 1,
        Maximum = 10_000,
        Tolerance = 0.01m,
    };
}
