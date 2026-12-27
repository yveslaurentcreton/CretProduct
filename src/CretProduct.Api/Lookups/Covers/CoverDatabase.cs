using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Api.Pages;

namespace Api.Lookups.Covers;

// The page of a game in the database, with the fronts of its boxes. HasAskedTitle is false when the page does not know
// the game under the asked title.
internal sealed record CoverPage(Uri Address, string Title, bool HasAskedTitle, IReadOnlyList<CoverFront> Fronts);

// Region as the database names it, such as Europe or Germany. Null when it does not say.
internal sealed record CoverFront(Uri Picture, string? Region, int Width, int Height);

// The LaunchBox Games Database: scans of boxes by platform and region, made by volunteers. It has no interface for
// other programs and closes its search page for them. So the provider finds the page of a game, and this only reads it.
internal sealed partial class CoverDatabase(PublicWebClient web, ILogger<CoverDatabase> logger)
{
    public const string Site = "gamesdb.launchbox-app.com";

    private const string Pictures = "https://images.launchbox-app.com";
    private const int MaximumPages = 3;
    private const int MaximumBytes = 4 * 1024 * 1024;

    // The site refuses visitors who ask too much at once, so lookups wait for each other here.
    private static readonly SemaphoreSlim Turn = new(1);

    // How the database calls the platforms of the game type.
    private static readonly FrozenDictionary<string, string> Platforms = new Dictionary<string, string>
    {
        ["PlayStation"] = "Sony Playstation",
        ["PlayStation 2"] = "Sony Playstation 2",
        ["PlayStation 3"] = "Sony Playstation 3",
        ["PlayStation 4"] = "Sony Playstation 4",
        ["PlayStation 5"] = "Sony Playstation 5",
        ["PSP"] = "Sony PSP",
        ["PS Vita"] = "Sony Playstation Vita",
        ["Xbox"] = "Microsoft Xbox",
        ["Xbox 360"] = "Microsoft Xbox 360",
        ["Xbox One"] = "Microsoft Xbox One",
        ["Xbox Series X|S"] = "Microsoft Xbox Series X/S",
        ["Nintendo Switch"] = "Nintendo Switch",
        ["Nintendo Switch 2"] = "Nintendo Switch 2",
        ["Wii"] = "Nintendo Wii",
        ["Wii U"] = "Nintendo Wii U",
        ["GameCube"] = "Nintendo GameCube",
        ["Nintendo 64"] = "Nintendo 64",
        ["SNES"] = "Super Nintendo Entertainment System",
        ["NES"] = "Nintendo Entertainment System",
        ["Game Boy"] = "Nintendo Game Boy",
        ["Game Boy Color"] = "Nintendo Game Boy Color",
        ["Game Boy Advance"] = "Nintendo Game Boy Advance",
        ["Nintendo DS"] = "Nintendo DS",
        ["Nintendo 3DS"] = "Nintendo 3DS",
        ["Master System"] = "Sega Master System",
        ["Mega Drive"] = "Sega Genesis",
        ["Game Gear"] = "Sega Game Gear",
        ["Saturn"] = "Sega Saturn",
        ["Dreamcast"] = "Sega Dreamcast",
        ["PC"] = "Windows",
    }.ToFrozenDictionary();

    private readonly PublicWebClient _web = web;
    private readonly ILogger<CoverDatabase> _logger = logger;

    public static bool Knows(string platform) => Platforms.ContainsKey(platform);

    // Of the pages that the provider found: the one that knows the asked title, or else the first one about a game for
    // this platform. A game may stand there more than once, such as an ordinary and an international version.
    public async Task<CoverPage?> FindAsync(IReadOnlyList<string> addresses, string title, string platform, CancellationToken cancellationToken)
    {
        if (!Platforms.TryGetValue(platform, out var platformName))
        {
            return null;
        }

        var games = addresses.Select(address => GameNumber().Match(address)).Where(game => game.Success).DistinctBy(game => game.Groups["number"].Value).Take(MaximumPages);
        CoverPage? first = null;
        await Turn.WaitAsync(cancellationToken);
        try
        {
            foreach (var game in games)
            {
                var page = await ReadAsync(new Uri($"https://{Site}/games/details/{game.Groups["game"].Value}"), title, platformName, cancellationToken);
                if (page is { HasAskedTitle: true })
                {
                    return page;
                }

                first ??= page;
            }
        }
        finally
        {
            Turn.Release();
        }

        return first;
    }

    // Null when the page is about another platform, or when the site does not answer.
    private async Task<CoverPage?> ReadAsync(Uri address, string title, string platformName, CancellationToken cancellationToken)
    {
        if (await _web.FetchAsync(address, MaximumBytes, cancellationToken) is not { } download)
        {
            return null;
        }

        if (CoverPageData.Read(Encoding.UTF8.GetString(download.Content)) is not { } game)
        {
            LogOtherForm(download.Address);
            return null;
        }

        return game.IsReleased && platformName.Equals(game.Platform, StringComparison.OrdinalIgnoreCase)
            ? new CoverPage(download.Address, $"{game.Name} - LaunchBox Games Database", HasTitle(game, title), FrontsOf(game))
            : null;
    }

    private static bool HasTitle(CoverPageData game, string title) => game.OtherNames.Prepend(game.Name).Any(name => KeyOf(name) == KeyOf(title));

    private static List<CoverFront> FrontsOf(CoverPageData game) =>
        [.. game.Fronts.Select(front => new CoverFront(new Uri($"{Pictures}/{Uri.EscapeDataString(front.File)}"), front.Region, front.Width, front.Height))];

    // Letters and digits only, so "Pokémon: Blue & Red" and "Pokemon Blue and Red" are the same.
    private static string KeyOf(string title) => string.Concat(title
        .Replace("&", "and", StringComparison.Ordinal)
        .Normalize(NormalizationForm.FormD)
        .Where(character => char.IsLetterOrDigit(character) && CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark))
        .ToUpperInvariant();

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Address} has another form than expected, so its covers cannot be read.")]
    private partial void LogOtherForm(Uri address);

    // A game has several pages there, such as one with all its pictures, with the same number.
    [GeneratedRegex(@"^https://gamesdb\.launchbox-app\.com/games/(?:details|images)/(?<game>(?<number>[0-9]{1,9})(?:-[^/?#]*)?)", RegexOptions.IgnoreCase)]
    private static partial Regex GameNumber();
}
