using Api.Pages;
using Api.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests.Pages;

public sealed class PageReaderTests : IDisposable
{
    private const string Address = "https://contoso.example/book-17";

    private readonly StubWeb _web = new();
    private readonly PageReader _reader;

    public PageReaderTests() => _reader = new PageReader(new PublicWebClient(new HttpClient(_web, disposeHandler: false), NullLogger<PublicWebClient>.Instance));

    public void Dispose() => _web.Dispose();

    [Theory]
    [InlineData("<p>EAN: 9520000123451</p>", "9520000123451")]
    [InlineData("<p>GTIN 0952000012340</p>", "952000012340")]
    [InlineData("<p>UPC 952000012340</p>", "0952000012340")]
    [InlineData("<td>cb17 512</td>", "CB17-512")]
    [InlineData("{\"mpn\":\"CB17-512#ABB\"}", "CB17-512")]
    public async Task ReadAsync_PageShowsTheCode_ReportsIt(string html, string code)
    {
        // Arrange
        _web.AddPage(Address, html);

        // Act
        var content = await _reader.ReadAsync(new Uri(Address), [code], TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal([code], content!.Codes);
    }

    [Theory]
    [InlineData("<p>EAN: 9520000123451</p>", "9520000999995")]
    [InlineData("<p>CB17-5120</p>", "CB17-512")]
    [InlineData("<p>XCB17-512</p>", "CB17-512")]
    [InlineData("<p>99520000123451</p>", "9520000123451")]
    public async Task ReadAsync_PageShowsAnotherCode_DoesNotReportIt(string html, string code)
    {
        // Arrange
        _web.AddPage(Address, html);

        // Act
        var content = await _reader.ReadAsync(new Uri(Address), [code], TestContext.Current.CancellationToken);

        // Assert
        Assert.Empty(content!.Codes);
    }

    [Fact]
    public async Task ReadAsync_PageNamesImages_KeepsProductDataApartAndSkipsLogos()
    {
        // Arrange
        _web.AddPage(Address, """
            <meta content="/share.png" property="og:image" />
            <meta name="twitter:image" content="https://contoso.example/brand/logo.png" />
            <script type="application/ld+json">{"@graph":[{"@type":"Product","image":["https://img.example/1.png",{"url":"/2.png"}]}]}</script>
            <script type="application/ld+json">not json</script>
            """);

        // Act
        var content = await _reader.ReadAsync(new Uri(Address), [], TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["https://img.example/1.png", "https://contoso.example/2.png"], content!.ProductImages.Select(image => image.AbsoluteUri));
        Assert.Equal(["https://contoso.example/share.png"], content.SharedImages.Select(image => image.AbsoluteUri));
    }

    [Fact]
    public async Task ReadAsync_RedirectToAnInternalAddress_IsNotFollowed()
    {
        // Arrange
        _web.AddRedirect(Address, "http://192.168.1.1/secret");
        _web.AddPage("http://192.168.1.1/secret", "<p>CB17-512</p>");

        // Act
        var content = await _reader.ReadAsync(new Uri(Address), ["CB17-512"], TestContext.Current.CancellationToken);

        // Assert
        Assert.Null(content);
    }

    [Fact]
    public async Task ReadAsync_RedirectOnTheSameSite_IsFollowed()
    {
        // Arrange
        _web.AddRedirect(Address, "/en/book-17");
        _web.AddPage("https://contoso.example/en/book-17", "<p>CB17-512</p>");

        // Act
        var content = await _reader.ReadAsync(new Uri(Address), ["CB17-512"], TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["CB17-512"], content!.Codes);
    }
}
