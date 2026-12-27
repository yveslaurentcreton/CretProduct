using System.Text.Json;
using System.Text.Json.Nodes;
using Api.Products.Attributes;
using Api.Products.Types;

namespace Api.Tests.Products;

public sealed class AttributeNormalizationTests
{
    [Theory]
    [InlineData("screenSize", "17.3", "inch", "17.3")]
    [InlineData("screenSize", "43.9", "cm", "17.3")]
    [InlineData("storage", "1", "TB", "1000")]
    [InlineData("storage", "1024", "GB", "1000")]
    [InlineData("storage", "512", "GB", "512")]
    [InlineData("memory", "16384", "MB", "16")]
    [InlineData("weight", "2070", "g", "2.07")]
    [InlineData("weight", "4.56", "lb", "2.07")]
    [InlineData("weight", "4.6", "lb", "2.1")]
    [InlineData("weight", "183", "g", "0.183")]
    [InlineData("warranty", "2", "years", "24")]
    [InlineData("webcam", "720", "p", "0.9")]
    [InlineData("webcam", "1080", "p", "2.1")]
    [InlineData("brightness", "300", "cd/m2", "300")]
    public void Normalize_NumberInAnyAcceptedUnit_ReturnsTheUnitOfTheAttribute(string key, string value, string unit, string expected)
    {
        // Arrange
        var attribute = Laptop(key);

        // Act
        var normalized = attribute.Normalize(Json(value), unit);

        // Assert
        Assert.Equal(expected, normalized?.ToJsonString());
    }

    [Theory]
    [InlineData("screenSize", "17.3", "meter")]
    [InlineData("screenSize", "300", "inch")]
    [InlineData("memory", "\"a lot\"", "GB")]
    [InlineData("wifi", "\"Wi-Fi 9\"", null)]
    [InlineData("touchscreen", "\"yes\"", null)]
    [InlineData("processor", "\" \"", null)]
    [InlineData("processor", "\"N/A\"", null)]
    [InlineData("resolution", "\"Full HD\"", null)]
    public void Normalize_NotAValueOfTheAttribute_ReturnsNull(string key, string value, string? unit)
    {
        // Act
        var normalized = Laptop(key).Normalize(Json(value), unit);

        // Assert
        Assert.Null(normalized);
    }

    [Theory]
    [InlineData("Contoso® Chip™ C5-1334U", "Contoso Chip C5-1334U")]
    [InlineData("  Contoso   Chip(R) C5 ", "Contoso Chip C5")]
    public void Normalize_TextWithTradeMarksAndSpaces_ReturnsPlainText(string text, string expected)
    {
        // Act
        var normalized = Laptop("processor").Normalize(Json(JsonSerializer.Serialize(text)), unit: null);

        // Assert
        Assert.Equal(expected, normalized?.GetValue<string>());
    }

    [Theory]
    [InlineData("1920 x 1080")]
    [InlineData("1920x1080 pixels")]
    [InlineData("1080 × 1920")]
    [InlineData("Full HD (1920 X 1080)")]
    public void Normalize_ResolutionInAnyNotation_ReturnsLargestSideFirst(string text)
    {
        // Act
        var normalized = Laptop("resolution").Normalize(Json(JsonSerializer.Serialize(text)), unit: null);

        // Assert
        Assert.Equal("1920 x 1080", normalized?.GetValue<string>());
    }

    [Theory]
    [InlineData("screenSize", "17.3", "17.3", nameof(Agreement.Same))]
    [InlineData("screenSize", "17", "17.3", nameof(Agreement.LessSpecific))]
    [InlineData("screenSize", "15.6", "15", nameof(Agreement.MoreSpecific))]
    [InlineData("screenSize", "13.3", "13.6", nameof(Agreement.Different))]
    [InlineData("weight", "2.1", "2.07", nameof(Agreement.LessSpecific))]
    [InlineData("weight", "1.23", "1.24", nameof(Agreement.Same))]
    [InlineData("weight", "6.5", "6.7", nameof(Agreement.Different))]
    [InlineData("brightness", "250", "300", nameof(Agreement.Different))]
    [InlineData("storageType", "\"SSD\"", "\"NVMe SSD\"", nameof(Agreement.LessSpecific))]
    [InlineData("storageType", "\"SATA SSD\"", "\"NVMe SSD\"", nameof(Agreement.Different))]
    [InlineData("operatingSystem", "\"Windows 11 Home in S mode\"", "\"Windows 11\"", nameof(Agreement.MoreSpecific))]
    [InlineData("bluetooth", "\"5\"", "\"5.3\"", nameof(Agreement.LessSpecific))]
    [InlineData("color", "\"Silver\"", "\"Natural silver\"", nameof(Agreement.Same))]
    [InlineData("processor", "\"Chip C5-1334U\"", "\"Contoso Chip C5 1334U\"", nameof(Agreement.Same))]
    [InlineData("processor", "\"Chip C5-1334U\"", "\"Chip C7-1355U\"", nameof(Agreement.Different))]
    public void Compare_TwoValues_TellsHowTheyRelate(string key, string left, string right, string expected)
    {
        // Arrange
        var attribute = Laptop(key);

        // Act
        var agreement = attribute.Compare(attribute.Normalize(Json(left), unit: null)!, attribute.Normalize(Json(right), unit: null)!);

        // Assert
        Assert.Equal(expected, agreement.ToString());
    }

    [Theory]
    [InlineData("2007-11-16", "2007-11-16")]
    [InlineData(" 2007-11 ", "2007-11")]
    [InlineData("2007", "2007")]
    [InlineData("16 November 2007", null)]
    [InlineData("2007-13", null)]
    [InlineData("1007", null)]
    public void Normalize_Date_KeepsAsMuchAsThePageGives(string text, string? expected)
    {
        // Act
        var normalized = ReleaseDate.Normalize(Json(JsonSerializer.Serialize(text)), unit: null);

        // Assert
        Assert.Equal(expected, normalized?.GetValue<string>());
    }

    [Theory]
    [InlineData("2007-11-16", "2007-11-16", nameof(Agreement.Same))]
    [InlineData("2007-11-16", "2007", nameof(Agreement.MoreSpecific))]
    [InlineData("2007-11", "2007-11-16", nameof(Agreement.LessSpecific))]
    [InlineData("2007-11-16", "2007-11-12", nameof(Agreement.Different))]
    public void Compare_TwoDates_TellsHowTheyRelate(string left, string right, string expected)
    {
        // Act
        var agreement = ReleaseDate.Compare(JsonValue.Create(left), JsonValue.Create(right));

        // Assert
        Assert.Equal(expected, agreement.ToString());
    }

    private static AttributeDefinition ReleaseDate => GameType.Definition.FindAttribute("releaseDate")!;

    private static AttributeDefinition Laptop(string key) => LaptopType.Definition.FindAttribute(key)!;

    private static JsonElement Json(string json) => JsonElement.Parse(json);
}
