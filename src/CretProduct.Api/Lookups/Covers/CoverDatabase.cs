using System.Collections.Frozen;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Api.Pages;

namespace Api.Lookups.Covers;

// The page of a game in the database, with the fronts of its boxes. HasAskedTitle is false for a game that the site
// found under another name.
internal sealed record CoverPage(Uri Address, string Title, bool HasAskedTitle, IReadOnlyList<CoverFront> Fronts);

// Region as the database names it, such as Europe or Germany. Null when it does not say.
internal sealed record CoverFront(Uri Picture, string? Region, int Width, int Height);

// The LaunchBox Games Database: scans of boxes by platform and region, made by volunteers. It has no interface for
// other programs, so this reads its pages.
internal sealed partial class CoverDatabase(PublicWebClient web, ILogger<CoverDatabase> logger)
{
    private const string Site = "https://gamesdb.launchbox-app.com";
    private const string Pictures = "https://images.launchbox-app.com";
    private const string Front = "Box - Front";
    private const string Released = "Released";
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

    // Null when the site does not answer or does not know the game.
    public async Task<CoverPage?> FindAsync(string title, string platform, CancellationToken cancellationToken)
    {
        if (!Platforms.TryGetValue(platform, out var platformName))
        {
            return null;
        }

        await Turn.WaitAsync(cancellationToken);
        try
        {
            var results = await ReadAsync(new Uri($"{Site}/games/results/{Uri.EscapeDataString(title.Replace('/', ' '))}"), cancellationToken);
            if (results is null || FindGame(results, title, platformName) is not var (address, hasAskedTitle) || await ReadAsync(address, cancellationToken) is not { } page)
            {
                return null;
            }

            var fronts = FrontsIn(page);
            if (fronts.Count == 0)
            {
                LogNoFronts(address);
            }

            return new CoverPage(address, TextOf(PageTitle().Match(page).Groups[1].Value), hasAskedTitle, fronts);
        }
        finally
        {
            Turn.Release();
        }
    }

    // The game with exactly this title, or else the first one that the site gives: it knows the other names under which a
    // game came out, such as the European one. Fan-made versions are left out.
    private static (Uri Address, bool HasAskedTitle)? FindGame(string results, string title, string platformName)
    {
        var games = Results().Matches(results)
            .Where(result => TextOf(result.Groups["platform"].Value).Equals(platformName, StringComparison.OrdinalIgnoreCase))
            .Where(result => !result.Groups["status"].Success || TextOf(result.Groups["status"].Value) == Released)
            .Select(result => (Address: new Uri($"{Site}{result.Groups["path"].Value}"), HasAskedTitle: KeyOf(TextOf(result.Groups["title"].Value)) == KeyOf(title)))
            .OrderByDescending(game => game.HasAskedTitle)
            .ToList();
        return games.Count == 0 ? null : games[0];
    }

    // The page carries its data as one flat list, in which a field holds the position of its value.
    private static List<CoverFront> FrontsIn(string page)
    {
        if (Parse(PageData().Match(page).Groups[1].Value) is not { } data)
        {
            return [];
        }

        return
        [
            .. data.OfType<JsonObject>()
                .Where(item => item.ContainsKey("fullGameImageFileName") && Text(item, "imageTypeName") == Front)
                .Select(item => (File: Text(item, "fullGameImageFileName"), Region: Text(item, "regionName"), Width: Count(item, "fullGameImageWidth"), Height: Count(item, "fullGameImageHeight")))
                .Where(front => front.File is not null)
                .Select(front => new CoverFront(new Uri($"{Pictures}/{Uri.EscapeDataString(front.File!)}"), front.Region, front.Width, front.Height)),
        ];

        JsonNode? ValueOf(JsonObject item, string name) =>
            item[name] is JsonValue position && position.TryGetValue<int>(out var index) && index >= 0 && index < data.Count ? data[index] : null;

        string? Text(JsonObject item, string name) => ValueOf(item, name) is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

        int Count(JsonObject item, string name) => ValueOf(item, name) is JsonValue value && value.TryGetValue<int>(out var count) ? count : 0;
    }

    private static JsonArray? Parse(string json)
    {
        try
        {
            return JsonNode.Parse(json) as JsonArray;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Letters and digits only, so "Pokémon: Blue & Red" and "Pokemon Blue and Red" are the same.
    private static string KeyOf(string title) => string.Concat(title
        .Replace("&", "and", StringComparison.Ordinal)
        .Normalize(NormalizationForm.FormD)
        .Where(character => char.IsLetterOrDigit(character) && CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark))
        .ToUpperInvariant();

    private static string TextOf(string html) => WebUtility.HtmlDecode(html).Trim();

    private async Task<string?> ReadAsync(Uri address, CancellationToken cancellationToken) =>
        await _web.FetchAsync(address, MaximumBytes, cancellationToken) is { } download ? Encoding.UTF8.GetString(download.Content) : null;

    [LoggerMessage(Level = LogLevel.Warning, Message = "No covers on {Address}. The page may have changed.")]
    private partial void LogNoFronts(Uri address);

    [GeneratedRegex("""
        <a\s[^>]*href="(?<path>/games/details/[^"]+)"[^>]*>
        (?:(?!</a>).)*?<h3[^>]*>(?<title>[^<]*)</h3>\s*<p[^>]*>(?<platform>[^<]*)</p>
        (?:(?:(?!</a>).)*?class="releaseDate">\s*<span[^>]*>(?<status>[^<]*)</span>)?
        """, RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Results();

    [GeneratedRegex("""<script[^>]*id="__NUXT_DATA__"[^>]*>(.*?)</script>""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex PageData();

    [GeneratedRegex("<title>([^<]*)</title>", RegexOptions.IgnoreCase)]
    private static partial Regex PageTitle();
}
