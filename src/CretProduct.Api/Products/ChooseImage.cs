using Api.Data;
using Api.Pages;
using Microsoft.EntityFrameworkCore;

namespace Api.Products;

internal enum ChooseImageOutcome
{
    Chosen,
    NotKnown,
    NotAPicture,
}

internal sealed class ChooseImage(LookupDbContext database, ImageStore images, PageReader reader)
{
    private readonly LookupDbContext _database = database;
    private readonly ImageStore _images = images;
    private readonly PageReader _reader = reader;

    public async Task<ChooseImageOutcome> ExecuteAsync(Guid productId, string address, CancellationToken cancellationToken)
    {
        if (await FindAsync(productId, cancellationToken) is not { } product)
        {
            return ChooseImageOutcome.NotKnown;
        }

        if ((FindOwn(product, address) ?? await FetchAsync(address.Trim(), cancellationToken)) is not { } image)
        {
            return ChooseImageOutcome.NotAPicture;
        }

        product.Choose(image);
        await _database.SaveChangesAsync(cancellationToken);
        return ChooseImageOutcome.Chosen;
    }

    public async Task<bool> UndoAsync(Guid productId, CancellationToken cancellationToken)
    {
        if (await FindAsync(productId, cancellationToken) is not { } product)
        {
            return false;
        }

        product.Choose(null);
        await _database.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ChosenImage? FindOwn(Product product, string address) => product.Evidence.Images
        .Where(image => ImageRoutes.UrlOf(image.FileName) == address)
        .Select(image => new ChosenImage(image.FileName, image.Width, image.Height, Address: null))
        .FirstOrDefault();

    // People copy the address of the page as often as that of the picture.
    private async Task<ChosenImage?> FetchAsync(string address, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var url) || !PublicAddress.IsAllowed(url))
        {
            return null;
        }

        var stored = await _images.SaveAsync(url, ImageStore.SmallestCover, cancellationToken) ?? await FetchFromPageAsync(url, cancellationToken);
        return stored is null ? null : new ChosenImage(stored.FileName, stored.Width, stored.Height, url.AbsoluteUri);
    }

    private async Task<StoredImage?> FetchFromPageAsync(Uri page, CancellationToken cancellationToken)
    {
        var content = await _reader.ReadAsync(page, [], cancellationToken);
        foreach (var picture in (content?.SharedImages ?? []).Take(1).Concat((content?.ProductImages ?? []).Take(1)))
        {
            if (await _images.SaveAsync(picture, ImageStore.SmallestCover, cancellationToken) is { } stored)
            {
                return stored;
            }
        }

        return null;
    }

    private Task<Product?> FindAsync(Guid productId, CancellationToken cancellationToken) =>
        _database.Products.FirstOrDefaultAsync(product => product.Id == productId, cancellationToken);
}
