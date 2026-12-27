using System.Net;
using System.Net.Sockets;

namespace Api.Pages;

// Page and image addresses come from an AI and from other people's pages, so they may point anywhere. Only public
// addresses on the web's own ports are fetched. The connection itself is checked, so a name that resolves to an
// internal address does not get through either.
internal static class PublicAddress
{
    public static bool IsAllowed(Uri url)
    {
        if (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        if (!url.IsDefaultPort || url.UserInfo.Length > 0)
        {
            return false;
        }

        return !IPAddress.TryParse(url.IdnHost, out var address) || IsPublic(address);
    }

    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            return IsPublic(address.MapToIPv4());
        }

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsPublicVersion4(address.GetAddressBytes()),
            AddressFamily.InterNetworkV6 => IsPublicVersion6(address.GetAddressBytes()),
            _ => false,
        };
    }

    // Redirects are followed by the caller, which checks each address first.
    public static SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectCallback = ConnectAsync,
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        UseCookies = false,
        UseProxy = false,
    };

    private static bool IsPublicVersion4(byte[] parts) => parts[0] switch
    {
        0 or 10 or 127 => false,
        100 => parts[1] is < 64 or > 127,
        169 => parts[1] != 254,
        172 => parts[1] is < 16 or > 31,
        192 => parts[1] != 168 && !(parts[1] == 0 && parts[2] is 0 or 2),
        198 => parts[1] is not (18 or 19) && !(parts[1] == 51 && parts[2] == 100),
        203 => !(parts[1] == 0 && parts[2] == 113),
        >= 224 => false,
        _ => true,
    };

    // Only global unicast (2000::/3), without the ranges that embed an IPv4 address (6to4 and Teredo).
    private static bool IsPublicVersion6(byte[] parts) =>
        (parts[0] & 0xE0) == 0x20
        && !(parts[0] == 0x20 && parts[1] == 0x02)
        && !(parts[0] == 0x20 && parts[1] == 0x01 && parts[2] == 0 && parts[3] == 0);

    private static async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken);
        var allowed = addresses.Where(IsPublic).ToArray();
        if (allowed.Length == 0)
        {
            throw new HttpRequestException(HttpRequestError.ConnectionError, "The address is not public.");
        }

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(allowed, context.DnsEndPoint.Port, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
