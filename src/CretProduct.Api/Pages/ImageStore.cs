using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Api.Data;
using Microsoft.Extensions.Options;

namespace Api.Pages;

internal sealed record StoredImage(string FileName, string Address, int Width, int Height);

// Keeps product images as files, named after their content, so the same picture from two sites is stored once.
internal sealed partial class ImageStore(PublicWebClient web, IOptions<DataOptions> options)
{
    private const int MaximumBytes = 8 * 1024 * 1024;
    public const int SmallestPicture = 200;

    // Small, but someone looks whether it is the right one, and a small cover is better than none.
    public const int SmallestCover = 120;

    // A product picture is not a banner or a strip.
    private const int MaximumProportion = 3;

    private readonly PublicWebClient _web = web;
    private readonly string _directory = options.Value.ImageDirectory;

    public async Task<StoredImage?> SaveAsync(Uri address, int smallestSide, CancellationToken cancellationToken)
    {
        var download = await _web.FetchAsync(address, MaximumBytes, cancellationToken);
        if (download is null || ExtensionOf(download.Content) is not { } extension || ImageSize.Read(download.Content) is not var (width, height))
        {
            return null;
        }

        if (Math.Min(width, height) < smallestSide || Math.Max(width, height) > Math.Min(width, height) * MaximumProportion)
        {
            return null;
        }

        var fileName = $"{Convert.ToHexStringLower(SHA256.HashData(download.Content))[..32]}{extension}";
        await WriteAsync(Path.Combine(_directory, fileName), download.Content, cancellationToken);
        return new StoredImage(fileName, address.AbsoluteUri, width, height);
    }

    public string? FindFile(string fileName)
    {
        var path = Path.Combine(_directory, fileName);
        return FileNames().IsMatch(fileName) && File.Exists(path) ? path : null;
    }

    public static string MediaTypeOf(string path) => Path.GetExtension(path) switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "image/jpeg",
    };

    // Two pages may name the same picture at the same moment, so each writes a file of its own first.
    private async Task WriteAsync(string path, byte[] content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);
        var unfinished = $"{path}.{Guid.NewGuid():N}";
        await File.WriteAllBytesAsync(unfinished, content, cancellationToken);
        File.Move(unfinished, path, overwrite: true);
    }

    // From the content: a site may label anything as an image.
    private static string? ExtensionOf(ReadOnlySpan<byte> content) => content switch
    {
        [0xFF, 0xD8, 0xFF, ..] => ".jpg",
        [0x89, 0x50, 0x4E, 0x47, ..] => ".png",
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => ".webp",
        _ => null,
    };

    [GeneratedRegex(@"^[0-9a-f]{32}\.(jpg|png|webp)$")]
    private static partial Regex FileNames();
}
