using System.Net;
using Api.Pages;

namespace Api.Tests.Pages;

public sealed class PageTests
{
    [Theory]
    [InlineData("https://contoso.example/page", true)]
    [InlineData("http://203.0.114.10/page", true)]
    [InlineData("https://[2606:4700::1111]/page", true)]
    [InlineData("ftp://contoso.example/page", false)]
    [InlineData("https://contoso.example:8443/page", false)]
    [InlineData("https://user:secret@contoso.example/page", false)]
    [InlineData("http://127.0.0.1/page", false)]
    [InlineData("http://2130706433/page", false)]
    [InlineData("http://[::1]/page", false)]
    [InlineData("http://169.254.169.254/latest", false)]
    [InlineData("file:///etc/passwd", false)]
    public void IsAllowed_Address_AcceptsOnlyThePublicWeb(string address, bool expected)
    {
        // Act
        var isAllowed = PublicAddress.IsAllowed(new Uri(address));

        // Assert
        Assert.Equal(expected, isAllowed);
    }

    [Theory]
    [InlineData("8.8.8.8", true)]
    [InlineData("10.1.2.3", false)]
    [InlineData("172.16.0.1", false)]
    [InlineData("172.32.0.1", true)]
    [InlineData("192.168.1.1", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("224.0.0.1", false)]
    [InlineData("255.255.255.255", false)]
    [InlineData("::", false)]
    [InlineData("::ffff:10.1.2.3", false)]
    [InlineData("::ffff:8.8.8.8", true)]
    [InlineData("fe80::1", false)]
    [InlineData("fd00::1", false)]
    [InlineData("64:ff9b::a01:203", false)]
    [InlineData("2002:a01:203::1", false)]
    [InlineData("2001:4860:4860::8888", true)]
    public void IsPublic_IpAddress_RefusesInternalRanges(string address, bool expected)
    {
        // Act
        var isPublic = PublicAddress.IsPublic(IPAddress.Parse(address));

        // Assert
        Assert.Equal(expected, isPublic);
    }

    [Theory]
    [InlineData("https://www.contoso.example/a", "contoso")]
    [InlineData("https://support.contoso.co.uk/a", "contoso")]
    [InlineData("https://contoso.be", "contoso")]
    public void Of_Address_ReturnsTheNameOfTheSite(string url, string expected)
    {
        // Act
        var name = SiteName.Of(url);

        // Assert
        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData("https://support.contoso.example/a", "Contoso", true)]
    [InlineData("https://contoso-outlet.example/a", "Contoso", false)]
    [InlineData("https://contoso.shop.example/a", "Contoso", false)]
    [InlineData("https://www.mi.com/a", "Xiaomi", true)]
    [InlineData("https://contoso.example/a", "", false)]
    public void BelongsTo_SiteAndBrand_RecognizesTheMakersOwnSite(string url, string brand, bool expected)
    {
        // Act
        var belongs = SiteName.BelongsTo(url, brand);

        // Assert
        Assert.Equal(expected, belongs);
    }

    [Theory]
    [InlineData("https://www.contoso.example/a/?utm_source=x#top", "http://contoso.example/a")]
    [InlineData("https://contoso.example/a?id=1&gclid=2", "https://contoso.example/a?id=1")]
    public void Of_TwoAddressesOfOnePage_GiveTheSameKey(string left, string right)
    {
        // Act
        var keys = (PageKey.Of(left), PageKey.Of(right));

        // Assert
        Assert.Equal(keys.Item1, keys.Item2);
    }
}
