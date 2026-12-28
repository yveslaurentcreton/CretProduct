namespace Api.Products.Types;

internal static class ProductTypes
{
    public static ProductType General => GeneralType.Definition;

    public static IReadOnlyList<ProductType> All { get; } =
    [
        LaptopType.Definition,
        SmartphoneType.Definition,
        TabletType.Definition,
        MonitorType.Definition,
        PrinterType.Definition,
        GameType.Definition,
        FilmType.Definition,
        MusicType.Definition,
        BookType.Definition,
        GeneralType.Definition,
    ];

    public static ProductType? Find(string? key) => All.FirstOrDefault(type => type.Key == key);
}
