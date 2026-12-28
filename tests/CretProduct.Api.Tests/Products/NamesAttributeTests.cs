using System.Text.Json;
using System.Text.Json.Nodes;
using Api.Products.Attributes;

namespace Api.Tests.Products;

public sealed class NamesAttributeTests
{
    [Theory]
    [InlineData("English,French ;  Dutch", "English, French, Dutch")]
    [InlineData("English, english", "English")]
    [InlineData("Alex  Example, unknown", "Alex Example")]
    public void Normalize_SeveralNames_SeparatesThemByCommas(string text, string expected) =>
        Assert.Equal(expected, Names().Normalize(JsonSerializer.SerializeToElement(text), unit: null)!.GetValue<string>());

    [Theory]
    [InlineData("\" , \"")]
    [InlineData("\"n/a\"")]
    [InlineData("3")]
    public void Normalize_NoNames_ReturnsNull(string value) => Assert.Null(Names().Normalize(JsonElement.Parse(value), unit: null));

    [Theory]
    [InlineData("English, French", "French, English", "Same")]
    [InlineData("R. J. Sample", "Robin Sample", "Same")]
    [InlineData("Chloé Exámple", "Chloe Example", "Same")]
    [InlineData("English, French, Dutch", "French, English", "MoreSpecific")]
    [InlineData("English", "French, English", "LessSpecific")]
    [InlineData("English, French", "English, German", "Different")]
    [InlineData("Alex Example", "Robin Sample", "Different")]
    public void Compare_Lists_LooksAtTheNamesAndNotAtTheirOrder(string left, string right, string expected) =>
        Assert.Equal(expected, Names().Compare(JsonValue.Create(left), JsonValue.Create(right)).ToString());

    [Theory]
    [InlineData("Alex Example, Robin Sample", "Robin Sample, Sam Placeholder", "Same")]
    [InlineData("Alex Example", "Sam Placeholder", "Different")]
    public void Compare_SelectionsOutOfMany_AgreeWhenTheyShareAName(string left, string right, string expected) =>
        Assert.Equal(expected, Names(isSelection: true).Compare(JsonValue.Create(left), JsonValue.Create(right)).ToString());

    private static NamesAttribute Names(bool isSelection = false) => new() { Key = "names", Label = "Names", Group = "Group", Guidance = "Names.", IsSelection = isSelection };
}
