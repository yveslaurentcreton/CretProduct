using System.Collections.Frozen;
using Api.Products;

namespace Api.Pages;

// The name of a site without country and subdomain: "contoso" for www.contoso.com and support.contoso.co.uk. Two pages
// of one site are one source.
internal static class SiteName
{
    private static readonly FrozenSet<string> SecondLevels = FrozenSet.ToFrozenSet(["co", "com", "net", "org", "ac", "gov"], StringComparer.OrdinalIgnoreCase);

    // Makers whose site does not carry the brand's name.
    private static readonly FrozenDictionary<string, string[]> OtherSites = new Dictionary<string, string[]>
    {
        ["HEWLETTPACKARD"] = ["hp"],
        ["HPINC"] = ["hp"],
        ["KYOCERA"] = ["kyoceradocumentsolutions"],
        ["LOGITECH"] = ["logitechg"],
        ["LOGITECHG"] = ["logitech"],
        ["REDMI"] = ["mi"],
        ["POCO"] = ["mi", "po"],
        ["XIAOMI"] = ["mi"],
    }.ToFrozenDictionary();

    public static string Of(string url) => Uri.TryCreate(url, UriKind.Absolute, out var address) ? Of(address) : url;

    public static string Of(Uri url)
    {
        var labels = url.IdnHost.ToLowerInvariant().Split('.');
        if (labels.Length < 2)
        {
            return url.IdnHost;
        }

        var hasCountrySecondLevel = labels.Length > 2 && labels[^1].Length == 2 && SecondLevels.Contains(labels[^2]);
        return hasCountrySecondLevel ? labels[^3] : labels[^2];
    }

    public static bool BelongsTo(string url, string brand)
    {
        var name = PartNumber.Normalize(brand);
        var site = Of(url);
        return name.Length > 0
            && (PartNumber.Normalize(site) == name || (OtherSites.TryGetValue(name, out var sites) && sites.Contains(site)));
    }
}
