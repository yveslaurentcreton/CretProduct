using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Api.Tests.Support;

// The web as the tests need it: every address that is not known answers 404.
internal sealed class StubWeb : HttpMessageHandler
{
    private readonly ConcurrentDictionary<string, Func<HttpResponseMessage>> _pages = new();
    private readonly ConcurrentQueue<string> _visited = new();

    // Every address that was asked for, known or not.
    public IReadOnlyCollection<string> Visited => _visited;

    public void AddPage(string url, string html) => _pages[url] = () => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(html, Encoding.UTF8, "text/html"),
    };

    public void AddRedirect(string url, string target) => _pages[url] = () =>
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(target, UriKind.RelativeOrAbsolute);
        return response;
    };

    public void AddImage(string url, int width, int height) => _pages[url] = () => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new ByteArrayContent(PngHeader(width, height)),
    };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var address = request.RequestUri!.AbsoluteUri;
        _visited.Enqueue(address);
        var response = _pages.TryGetValue(address, out var create) ? create() : new HttpResponseMessage(HttpStatusCode.NotFound);
        response.RequestMessage = request;
        return Task.FromResult(response);
    }

    private static byte[] PngHeader(int width, int height) =>
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52,
        .. BitConverter.GetBytes(IPAddress.HostToNetworkOrder(width)),
        .. BitConverter.GetBytes(IPAddress.HostToNetworkOrder(height)),
        8, 6, 0, 0, 0,
    ];
}
