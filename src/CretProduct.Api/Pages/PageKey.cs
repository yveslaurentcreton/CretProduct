namespace Api.Pages;

// The same for two addresses of one page: without scheme, "www", fragment, tracking parameters and closing slash.
internal static class PageKey
{
    private static readonly string[] TrackingPrefixes = ["utm_", "gclid", "fbclid", "srsltid", "msclkid", "ref="];

    public static string Of(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var address))
        {
            return url;
        }

        var host = address.IdnHost.ToLowerInvariant();
        var parameters = address.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(parameter => !TrackingPrefixes.Any(prefix => parameter.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));
        return $"{(host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host)}{address.AbsolutePath.TrimEnd('/')}?{string.Join('&', parameters)}";
    }
}
