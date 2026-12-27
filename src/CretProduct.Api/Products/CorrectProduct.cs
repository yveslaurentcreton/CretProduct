using System.Text.Json;
using Api.Data;
using Api.Products.Types;
using Microsoft.EntityFrameworkCore;

namespace Api.Products;

internal enum CorrectProductOutcome
{
    Corrected,
    NotKnown,
    NotAValue,
}

internal sealed class CorrectProduct(LookupDbContext database, TimeProvider time)
{
    private readonly LookupDbContext _database = database;
    private readonly TimeProvider _time = time;

    public async Task<CorrectProductOutcome> ExecuteAsync(Guid productId, string key, JsonElement value, CancellationToken cancellationToken)
    {
        var product = await FindAsync(productId, cancellationToken);
        if (product is null || ProductTypes.Find(product.Type)?.FindAttribute(key) is not { } attribute)
        {
            return CorrectProductOutcome.NotKnown;
        }

        if (attribute.Normalize(value, unit: null) is not { } normalized)
        {
            return CorrectProductOutcome.NotAValue;
        }

        product.Correct(key, normalized.ToJsonString(), _time.GetUtcNow());
        await _database.SaveChangesAsync(cancellationToken);
        return CorrectProductOutcome.Corrected;
    }

    public async Task<bool> UndoAsync(Guid productId, string key, CancellationToken cancellationToken)
    {
        if (await FindAsync(productId, cancellationToken) is not { } product)
        {
            return false;
        }

        product.RemoveCorrection(key);
        await _database.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task<Product?> FindAsync(Guid productId, CancellationToken cancellationToken) =>
        _database.Products.FirstOrDefaultAsync(product => product.Id == productId, cancellationToken);
}
