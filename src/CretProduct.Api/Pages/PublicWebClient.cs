using System.Net;

namespace Api.Pages;

internal sealed record Download(Uri Address, string? MediaType, byte[] Content);

// Fetches from public addresses only, within limits of time and size. What cannot be fetched is null: pages that
// refuse automated visits are normal.
internal sealed partial class PublicWebClient(HttpClient http, ILogger<PublicWebClient> logger)
{
    private const int MaximumRedirects = 5;

    private readonly HttpClient _http = http;
    private readonly ILogger<PublicWebClient> _logger = logger;

    public async Task<Download?> FetchAsync(Uri address, int maximumBytes, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await FollowAsync(address, cancellationToken);
            if (response is null || !response.IsSuccessStatusCode)
            {
                LogRefused(address, response?.StatusCode);
                return null;
            }

            var content = await ReadAsync(response.Content, maximumBytes, cancellationToken);
            return new Download(response.RequestMessage!.RequestUri!, response.Content.Headers.ContentType?.MediaType, content);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or UriFormatException || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogFailed(address, exception.Message);
            return null;
        }
    }

    private async Task<HttpResponseMessage?> FollowAsync(Uri address, CancellationToken cancellationToken)
    {
        for (var redirects = 0; redirects <= MaximumRedirects; redirects++)
        {
            if (!PublicAddress.IsAllowed(address))
            {
                return null;
            }

            var response = await _http.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!IsRedirect(response.StatusCode) || response.Headers.Location is not { } location)
            {
                return response;
            }

            response.Dispose();
            address = new Uri(address, location);
        }

        return null;
    }

    // Reads up to the maximum: the head of a page, which is what matters, comes first.
    private static async Task<byte[]> ReadAsync(HttpContent content, int maximumBytes, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var block = new byte[81920];
        int read;
        while (buffer.Length < maximumBytes && (read = await stream.ReadAsync(block.AsMemory(0, (int)Math.Min(block.Length, maximumBytes - buffer.Length)), cancellationToken)) > 0)
        {
            buffer.Write(block, 0, read);
        }

        return buffer.ToArray();
    }

    private static bool IsRedirect(HttpStatusCode status) => (int)status is 301 or 302 or 303 or 307 or 308;

    [LoggerMessage(Level = LogLevel.Information, Message = "Not given: {Address} ({StatusCode}).")]
    private partial void LogRefused(Uri address, HttpStatusCode? statusCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "Not readable: {Address} ({Reason})")]
    private partial void LogFailed(Uri address, string reason);
}
