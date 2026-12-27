using Api.Products.Attributes;

namespace Api.Products.Types;

internal static class TabletType
{
    public static ProductType Definition { get; } = new("tablet", "Tablet",
    [
        CommonAttributes.Processor,
        CommonAttributes.ProcessorCores,
        CommonAttributes.Memory,
        CommonAttributes.Storage,
        CommonAttributes.ScreenSize,
        CommonAttributes.Resolution,
        CommonAttributes.PanelType,
        CommonAttributes.Brightness,
        CommonAttributes.RefreshRate,
        CommonAttributes.MainCamera,
        CommonAttributes.FrontCamera,
        CommonAttributes.MobileNetwork,
        CommonAttributes.Wifi,
        CommonAttributes.Bluetooth,
        CommonAttributes.UsbConnector,
        CommonAttributes.AudioJack,
        CommonAttributes.BatteryEnergy,
        CommonAttributes.BatteryCapacity,
        new YesNoAttribute
        {
            Key = "penSupport",
            Label = "Pen support",
            Group = AttributeGroups.General,
            Guidance = "Whether the maker offers an active pen for this tablet.",
        },
        CommonAttributes.Weight,
        CommonAttributes.OperatingSystem,
        CommonAttributes.Warranty,
        CommonAttributes.Color,
    ]);
}
