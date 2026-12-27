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

    [Fact]
    public async Task FindAsync_GameOnSeveralPlatforms_ReadsTheFrontsOfTheAskedOne()
    {
        // Arrange
        SampleGame.AddCoverDatabase(_web);

        // Act
        var page = await _database.FindAsync("Sky Harbour", "PlayStation 2", Cancellation);

        // Assert
        Assert.NotNull(page);
        Assert.Equal(new Uri(SampleGame.DatabasePage), page.Address);
        Assert.Equal("Sky Harbour - Games Database", page.Title);
        Assert.Equal(
            [
                new CoverFront(new Uri("https://images.launchbox-app.com/america.png"), "North America", 810, 1100),
                new CoverFront(new Uri("https://images.launchbox-app.com/europe.png"), "Europe", 800, 1100),
            ],
            page.Fronts);
    }

    [Theory]
    [InlineData("Séb & Max: Part 1", true)]
    [InlineData("Max and the Lighthouse", false)]
    public async Task FindAsync_OtherNotationOrName_FindsTheReleasedGame(string title, bool hasAskedTitle)
    {
        // Arrange
        SampleGame.AddCoverDatabase(_web);
        _web.AddPage($"https://gamesdb.launchbox-app.com/games/results/{Uri.EscapeDataString(title)}", """
            <a href="/games/details/80-seb-max-part-1"><h3>Seb and Max: Part 1++</h3><p>Nintendo Wii</p><div class="releaseDate"> <span>ROM Hack</span></div></a>
            <a href="/games/details/77-sky-harbour"><h3>Seb &amp; Max - Part 1</h3><p>Nintendo Wii</p><div class="releaseDate"> <span>Released</span></div></a>
            <a href="/games/details/81-seb-max-part-2"><h3>Seb &amp; Max - Part 2</h3><p>Nintendo Wii</p></a>
            """);

        // Act
        var page = await _database.FindAsync(title, "Wii", Cancellation);

        // Assert
        Assert.Equal(new Uri(SampleGame.DatabasePage), page?.Address);
        Assert.Equal(hasAskedTitle, page?.HasAskedTitle);
    }

    [Fact]
    public async Task FindAsync_PageInAnotherForm_HasNoFronts()
    {
        // Arrange
        SampleGame.AddCoverDatabase(_web);
        _web.AddPage(SampleGame.DatabasePage, "<title>Sky Harbour</title><p>A new design</p>");

        // Act
        var page = await _database.FindAsync("Sky Harbour", "PlayStation 2", Cancellation);

        // Assert
        Assert.Empty(page!.Fronts);
    }

    [Fact]
    public async Task FindAsync_UnknownGame_ReturnsNull()
    {
        // Act
        var page = await _database.FindAsync("Sky Harbour", "PlayStation 2", Cancellation);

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
