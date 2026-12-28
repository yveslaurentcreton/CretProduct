using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Api.Products;

namespace Api.Pages;

// Codes: which of the asked codes the page shows. ProductImages stand in its product data; SharedImages are what it
// offers to whoever shares the page, which may be anything.
internal sealed record PageContent(IReadOnlyList<string> Codes, IReadOnlyList<Uri> ProductImages, IReadOnlyList<Uri> SharedImages);

internal sealed partial class PageReader(PublicWebClient web)
{
    private const int MaximumBytes = 4 * 1024 * 1024;

    private readonly PublicWebClient _web = web;

    public async Task<PageContent?> ReadAsync(Uri address, IReadOnlyCollection<string> codes, CancellationToken cancellationToken)
    {
        var download = await _web.FetchAsync(address, MaximumBytes, cancellationToken);
        if (download?.MediaType is not ("text/html" or "application/xhtml+xml" or "text/plain" or "application/json"))
        {
            return null;
        }

        var page = Encoding.UTF8.GetString(download.Content);
        var productImages = ProductData().Matches(page).SelectMany(script => ImagesIn(script.Groups[1].Value));
        var sharedImages = MetaTags().Matches(page)
            .Where(tag => ImageProperty().IsMatch(tag.Value))
            .Select(tag => ContentAttribute().Match(tag.Value).Groups[1].Value);
        return new PageContent(
            [.. codes.Where(code => Shows(page, code))],
            AddressesOf(productImages, download.Address),
            AddressesOf(sharedImages, download.Address));
    }

    // Digits and letters in this order, with nothing but spaces and dashes between them, and not as part of a longer code.
    private static bool Shows(string page, string code)
    {
        var characters = Barcode.Normalize(code) is null ? PartNumber.Normalize(code) : code.TrimStart('0');
        if (characters.Length < 4)
        {
            return false;
        }

        var pattern = string.Join("[ \\-]?", characters.Select(character => Regex.Escape(character.ToString())));
        return Regex.IsMatch(page, $"(?<![A-Z1-9]){pattern}(?![A-Z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    // A page without a picture of the product often names the logo of the site.
    private static List<Uri> AddressesOf(IEnumerable<string> images, Uri page) =>
    [
        .. images
            .Where(image => !image.Contains("logo", StringComparison.OrdinalIgnoreCase))
            .Select(image => Uri.TryCreate(page, WebUtility.HtmlDecode(image), out var url) ? url : null)
            .OfType<Uri>()
            .Where(PublicAddress.IsAllowed)
            .Distinct(),
    ];

    private static List<string> ImagesIn(string productData)
    {
        try
        {
            var data = JsonNode.Parse(productData, documentOptions: new JsonDocumentOptions { AllowTrailingCommas = true });
            return [.. ProductsIn(data).SelectMany(product => AddressesIn(product["image"]))];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static IEnumerable<JsonObject> ProductsIn(JsonNode? node) => node switch
    {
        JsonArray list => list.SelectMany(ProductsIn),
        JsonObject data when IsProduct(data) => [data],
        JsonObject data => ProductsIn(data["@graph"]).Concat(ProductsIn(data["mainEntity"])),
        _ => [],
    };

    private static bool IsProduct(JsonObject data) =>
        data["@type"] is JsonArray types ? types.Any(type => IsProductName(type)) : IsProductName(data["@type"]);

    // A shop describes a product; a library or a collectors' database describes the work itself.
    private static bool IsProductName(JsonNode? type) => type?.ToString() is
        "Product" or "ProductGroup" or "IndividualProduct" or "ProductModel" or "Book" or "Movie" or "TVSeries" or "MusicAlbum" or "MusicRelease" or "VideoGame";

    private static IEnumerable<string> AddressesIn(JsonNode? image) => image switch
    {
        JsonArray list => list.SelectMany(AddressesIn),
        JsonObject data => AddressesIn(data["url"] ?? data["contentUrl"]),
        JsonValue value => [value.ToString()],
        _ => [],
    };

    [GeneratedRegex("""<script[^>]*application/ld\+json[^>]*>(.*?)</script>""", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex ProductData();

    [GeneratedRegex("""<meta\s[^>]*>""", RegexOptions.IgnoreCase)]
    private static partial Regex MetaTags();

    [GeneratedRegex("""(?:property|name)\s*=\s*["'](?:og:image(?::url|:secure_url)?|twitter:image)["']""", RegexOptions.IgnoreCase)]
    private static partial Regex ImageProperty();

    [GeneratedRegex("""\scontent\s*=\s*["']([^"']+)["']""", RegexOptions.IgnoreCase)]
    private static partial Regex ContentAttribute();
}
