using System.Text.Json;
using Api.Lookups.Answers;
using Api.Lookups.Evidence;
using Api.Products.Types;

namespace Api.Tests.Lookups;

public sealed class AttributeJudgeTests
{
    private const int Maker = 1;
    private const int Shop = 2;
    private const int OtherShop = 3;
    private const int Database = 4;
    private const int MakerSeriesPage = 5;
    private const int SameShopAgain = 6;

    private static readonly PageWeights Weights = new(
        [
            Page(Maker, "https://contoso.example/book-17", PageKind.Manufacturer, "CB17-512"),
            Page(Shop, "https://northwind.example/cb17", PageKind.Shop, "CB17-512"),
            Page(OtherShop, "https://fabrikam.example/cb17", PageKind.Shop, "CB17-512"),
            Page(Database, "https://specs.example/cb17", PageKind.Database, "CB17-512"),
            Page(MakerSeriesPage, "https://support.contoso.example/series", PageKind.Manufacturer),
            Page(SameShopAgain, "https://nl.northwind.example/cb17", PageKind.Shop, "CB17-512"),
        ],
        ["CB17-512"]);

    [Fact]
    public void Judge_MakerAgainstADatabase_KeepsTheMakersValueAndShowsTheOther()
    {
        // Act
        var judged = Judge("wifi", ("\"Wi-Fi 6E\"", [Database]), ("\"Wi-Fi 5\"", [Maker, Shop]));

        // Assert
        Assert.Equal("Wi-Fi 5", judged!.Value.GetValue<string>());
        Assert.Equal(Certainty.Confirmed, judged.Certainty);
        Assert.Equal([Maker, Shop], judged.Pages);
        var deviation = Assert.Single(judged.Deviations);
        Assert.Equal("Wi-Fi 6E", deviation.Value.GetValue<string>());
        Assert.Equal([Database], deviation.Pages);
    }

    [Fact]
    public void Judge_MakerAloneAgainstTwoShops_KeepsTheMakersValueAsDisputed()
    {
        // Act
        var judged = Judge("usbCPorts", ("2", [Shop, OtherShop]), ("1", [Maker]));

        // Assert
        Assert.Equal(1, judged!.Value.GetValue<decimal>());
        Assert.Equal(Certainty.Disputed, judged.Certainty);
    }

    [Fact]
    public void Judge_OneSite_IsNeverConfirmed()
    {
        // Act
        var fromMaker = Judge("memory", ("16", [Maker]));
        var fromTwoPagesOfOneShop = Judge("memory", ("16", [Shop, SameShopAgain]));

        // Assert
        Assert.Equal(Certainty.Single, fromMaker!.Certainty);
        Assert.Equal(Certainty.Single, fromTwoPagesOfOneShop!.Certainty);
    }

    [Fact]
    public void Judge_SeriesPageOfTheMakerAgainstTwoShops_FollowsTheShops()
    {
        // Act
        var judged = Judge("memory", ("8", [MakerSeriesPage]), ("16", [Shop, OtherShop]));

        // Assert
        Assert.Equal(16, judged!.Value.GetValue<decimal>());
        Assert.Equal(Certainty.Confirmed, judged.Certainty);
    }

    [Fact]
    public void Judge_EquallyStrongValues_IsDisputed()
    {
        // Act
        var judged = Judge("brightness", ("250", [Shop, Database]), ("300", [OtherShop, MakerSeriesPage]));

        // Assert
        Assert.Equal(300, judged!.Value.GetValue<decimal>());
        Assert.Equal(Certainty.Disputed, judged.Certainty);
    }

    [Fact]
    public void Judge_ShopAgainstADatabase_FollowsTheDatabase()
    {
        // Act
        var judged = Judge("wifi", ("\"Wi-Fi 5\"", [Shop]), ("\"Wi-Fi 6\"", [Database]));

        // Assert
        Assert.Equal("Wi-Fi 6", judged!.Value.GetValue<string>());
        Assert.Equal(Certainty.Disputed, judged.Certainty);
    }

    // A shop with one layout in its title and another in its table.
    [Fact]
    public void Judge_PageThatContradictsItself_ConfirmsNeitherValue()
    {
        // Act
        var judged = Judge("keyboardLayout", ("\"AZERTY\"", [Shop]), ("\"QWERTY\"", [Shop, Database]));

        // Assert
        Assert.Equal("QWERTY", judged!.Value.GetValue<string>());
        Assert.Equal(Certainty.Disputed, judged.Certainty);
        Assert.Equal([Shop, Database], judged.Pages);
        Assert.Equal([Shop], Assert.Single(judged.Deviations).Pages);
    }

    [Fact]
    public void Judge_MakerThatContradictsItself_FollowsTwoOtherSites()
    {
        // Act
        var judged = Judge("memory", ("8", [Maker]), ("16", [Maker, Shop, Database]));

        // Assert
        Assert.Equal(16, judged!.Value.GetValue<decimal>());
        Assert.Equal(Certainty.Confirmed, judged.Certainty);
    }

    [Fact]
    public void Judge_OnlyOnePageAndItContradictsItself_IsDisputed()
    {
        // Act
        var judged = Judge("memory", ("8", [Shop]), ("16", [Shop]));

        // Assert
        Assert.Equal(8, judged!.Value.GetValue<decimal>());
        Assert.Equal(Certainty.Disputed, judged.Certainty);
        Assert.Single(judged.Deviations);
    }

    // Saying the same with more detail is no contradiction.
    [Fact]
    public void Judge_PageThatAddsDetail_StillCounts()
    {
        // Act
        var judged = Judge("storageType", ("\"SSD\"", [Shop, Database]), ("\"NVMe SSD\"", [Shop, OtherShop]));

        // Assert
        Assert.Equal("NVMe SSD", judged!.Value.GetValue<string>());
        Assert.Equal(Certainty.Confirmed, judged.Certainty);
        Assert.Empty(judged.Deviations);
    }

    [Fact]
    public void Judge_TwoSitesWithMoreDetail_ShowsTheDetail()
    {
        // Act
        var judged = Judge("storageType", ("\"SSD\"", [Maker]), ("\"NVMe SSD\"", [Shop, OtherShop]));

        // Assert
        Assert.Equal("NVMe SSD", judged!.Value.GetValue<string>());
        Assert.Equal(Certainty.Confirmed, judged.Certainty);
        Assert.Empty(judged.Deviations);
    }

    [Fact]
    public void Judge_OneSiteWithMoreDetail_ConfirmsTheMakersValue()
    {
        // Act
        var judged = Judge("weight", ("2.1", [Maker]), ("2.07", [Shop]));

        // Assert
        Assert.Equal(2.1m, judged!.Value.GetValue<decimal>());
        Assert.Equal(Certainty.Confirmed, judged.Certainty);
    }

    [Fact]
    public void Judge_SameValueInOtherUnits_CountsAsOneValue()
    {
        // Arrange
        Reading[] readings = [new(JsonElement.Parse("17.3"), [Shop], "inch"), new(JsonElement.Parse("43.9"), [Maker], "cm")];

        // Act
        var judged = AttributeJudge.Judge(LaptopType.Definition.FindAttribute("screenSize")!, readings, Weights);

        // Assert
        Assert.Equal([Maker, Shop], judged!.Pages);
        Assert.Equal(Certainty.Confirmed, judged.Certainty);
        Assert.Empty(judged.Deviations);
    }

    [Fact]
    public void Judge_NothingUsable_ReturnsNull()
    {
        // Act
        var fromUnknownPage = Judge("memory", ("16", [99]));
        var fromNonsense = Judge("wifi", ("\"fast\"", [Maker]));

        // Assert
        Assert.Null(fromUnknownPage);
        Assert.Null(fromNonsense);
    }

    private static JudgedAttribute? Judge(string key, params (string Value, int[] Pages)[] readings) => AttributeJudge.Judge(
        LaptopType.Definition.FindAttribute(key)!,
        [.. readings.Select(reading => new Reading(JsonElement.Parse(reading.Value), reading.Pages))],
        Weights);

    private static EvidencePage Page(int id, string url, PageKind kind, params string[] codes) => new()
    {
        Id = id,
        Url = url,
        Title = url,
        Kind = kind,
        SeenCodes = [],
        ReportedCodes = codes,
    };
}
