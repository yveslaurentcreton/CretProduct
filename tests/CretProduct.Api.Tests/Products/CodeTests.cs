using Api.Lookups;
using Api.Products;

namespace Api.Tests.Products;

public sealed class CodeTests
{
    [Theory]
    [InlineData("9520000123451", "9520000123451")]
    [InlineData("952000012340", "0952000012340")]
    [InlineData("0952000012340", "0952000012340")]
    [InlineData("00952000012340", "0952000012340")]
    [InlineData("95200002", "0000095200002")]
    public void Normalize_ValidBarcode_ReturnsThirteenDigits(string barcode, string expected)
    {
        // Act
        var normalized = Barcode.Normalize(barcode);

        // Assert
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("9520000123456")]
    [InlineData("952000012345")]
    [InlineData("952")]
    [InlineData("CB17-512")]
    public void Normalize_NotAValidBarcode_ReturnsNull(string text)
    {
        // Act
        var normalized = Barcode.Normalize(text);

        // Assert
        Assert.Null(normalized);
    }

    [Theory]
    [InlineData("CB17-512", "cb17 512", true)]
    [InlineData("CB17X#ABB", "CB17X", true)]
    [InlineData("CB17FN/A", "CB17LL/A", false)]
    [InlineData("CB17-512", "CB17-513", false)]
    [InlineData("", "CB17-512", false)]
    public void Match_TwoPartNumbers_IgnoresNotationAndMissingCountryVersion(string left, string right, bool expected)
    {
        // Act
        var matches = PartNumber.Match(left, right);

        // Assert
        Assert.Equal(expected, matches);
    }

    [Theory]
    [InlineData(" 952 0000 12345 1 ", "9520000123451")]
    [InlineData("CB17-512", null)]
    [InlineData("Contoso  Book 17", null)]
    [InlineData("12345678", null)]
    public void Read_Question_RecognizesABarcode(string text, string? expectedEan)
    {
        // Act
        var question = ProductQuestion.Read(text);

        // Assert
        Assert.NotNull(question);
        Assert.Equal(expectedEan, question.Ean);
    }

    [Theory]
    [InlineData("9520000123456")]
    [InlineData("   ")]
    public void Read_MistypedBarcodeOrNothing_ReturnsNull(string text)
    {
        // Act
        var question = ProductQuestion.Read(text);

        // Assert
        Assert.Null(question);
    }
}
