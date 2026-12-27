using Api.Lookups.Covers;
using Api.Pages;
using Api.Products.Types;
using Api.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests.Lookups;

public sealed class CoverDatabaseTests : IDisposable
{
    private readonly StubWeb _web = new();
    private readonly CoverDatabase _database;

    public CoverDatabaseTests()
    {
        var web = new PublicWebClient(new HttpClient(_web, disposeHandler: false), NullLogger<PublicWebClient>.Instance);
        _database = new CoverDatabase(web, NullLogger<CoverDatabase>.Instance);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _web.Dispose();

    [Theory]
    [InlineData("https://gamesdb.launchbox-app.com/games/details/77-sky-harbour?from=search")]
    [InlineData("https://gamesdb.launchbox-app.com/games/images/77-sky-harbour")]
    public async Task FindAsync_AnyPageOfTheGame_ReadsItsFronts(string address)
    {
        // Arrange
        SampleGame.AddCoverDatabase(_web);

        // Act
        var page = await _database.FindAsync([address], "Sky Harbour", "PlayStation 2", Cancellation);

        // Assert
        Assert.NotNull(page);
        Assert.Equal(new Uri(SampleGame.DatabasePage), page.Address);
        Assert.Equal("Sky Harbour - LaunchBox Games Database", page.Title);
        Assert.Equal(
            [
                new CoverFront(new Uri("https://images.launchbox-app.com/america.png"), "North America", 810, 1100),
                new CoverFront(new Uri("https://images.launchbox-app.com/europe.png"), "Europe", 800, 1100),
            ],
            page.Fronts);
    }

    [Theory]
    [InlineData("Séb & Max: Part 1", true)]
    [InlineData("Max and the Lighthouse", true)]
    [InlineData("Seb and Max: Part 2", false)]
    public async Task FindAsync_AnotherTitle_SaysWhetherThePageKnowsIt(string title, bool hasAskedTitle)
    {
        // Arrange
        SampleGame.AddCoverDatabase(_web, "Seb and Max - Part 1", otherName: "Max & the Lighthouse");

        // Act
        var page = await _database.FindAsync([SampleGame.DatabasePage], title, "PlayStation 2", Cancellation);

        // Assert
        Assert.Equal(hasAskedTitle, page?.HasAskedTitle);
    }

    // The ordinary game and an international version, or a game that is only there under other titles.
    [Theory]
    [InlineData("Sky Harbour", "Sky Harbour")]
    [InlineData("Cloud Haven", "Sky Harbour International")]
    public async Task FindAsync_SeveralPages_PrefersTheAskedTitle(string title, string expected)
    {
        // Arrange
        const string International = "https://gamesdb.launchbox-app.com/games/details/78-sky-harbour-international";
        SampleGame.AddCoverDatabase(_web, "Sky Harbour International", address: International);
        SampleGame.AddCoverDatabase(_web);

        // Act
        var page = await _database.FindAsync([International, SampleGame.DatabasePage], title, "PlayStation 2", Cancellation);

        // Assert
        Assert.Equal($"{expected} - LaunchBox Games Database", page?.Title);
    }

    // The provider may give any address. The site closes its search page for programs.
    [Theory]
    [InlineData("")]
    [InlineData("https://gamesdb.launchbox-app.com/games/results/Sky%20Harbour")]
    [InlineData("http://gamesdb.launchbox-app.com/games/details/77-sky-harbour")]
    [InlineData("https://gamesdb.launchbox-app.com.elsewhere.example/games/details/77-sky-harbour")]
    public async Task FindAsync_NoPageOfAGame_OpensNothing(string address)
    {
        // Act
        var page = await _database.FindAsync([address], "Sky Harbour", "PlayStation 2", Cancellation);

        // Assert
        Assert.Null(page);
        Assert.Empty(_web.Visited);
    }

    [Theory]
    [InlineData("GameCube", "Released")]
    [InlineData("PlayStation 2", "ROM Hack")]
    public async Task FindAsync_AnotherPlatformOrMadeByFans_ReturnsNull(string platform, string status)
    {
        // Arrange
        SampleGame.AddCoverDatabase(_web, status: status);

        // Act
        var page = await _database.FindAsync([SampleGame.DatabasePage], "Sky Harbour", platform, Cancellation);

        // Assert
        Assert.Null(page);
    }

    [Theory]
    [InlineData("<title>Sky Harbour</title><p>A new design</p>")]
    [InlineData("""<script id="__NUXT_DATA__">[{"other":1},2]</script>""")]
    public async Task FindAsync_PageInAnotherForm_ReturnsNull(string html)
    {
        // Arrange
        _web.AddPage(SampleGame.DatabasePage, html);

        // Act
        var page = await _database.FindAsync([SampleGame.DatabasePage], "Sky Harbour", "PlayStation 2", Cancellation);

        // Assert
        Assert.Null(page);
    }

    [Fact]
    public void Knows_EveryPlatformOfTheGameType()
    {
        // Act
        var platforms = GameType.Definition.FindAttribute(GameType.Platform)!.Options;

        // Assert
        Assert.All(platforms, platform => Assert.True(CoverDatabase.Knows(platform), platform));
    }
}
