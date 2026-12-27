using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Providers;

internal sealed record ProviderSettings
{
    public required string Name { get; init; }

    public required ProviderKind Kind { get; init; }

    public required string? Address { get; init; }

    public required string Model { get; init; }

    public required ProviderEffort Effort { get; init; }

    public required bool IsFast { get; init; }

    public required string? NewKey { get; init; }
}

internal sealed class ManageProviders(LookupDbContext database, KeyProtector keys, TimeProvider time)
{
    private readonly LookupDbContext _database = database;
    private readonly KeyProtector _keys = keys;
    private readonly TimeProvider _time = time;

    // The first provider is the default one.
    public async Task<Provider> AddAsync(ProviderSettings settings, CancellationToken cancellationToken)
    {
        var provider = new Provider { CreatedAt = _time.GetUtcNow() };
        Apply(provider, settings);
        provider.SetDefault(!await _database.Providers.AnyAsync(cancellationToken));
        _database.Providers.Add(provider);
        await _database.SaveChangesAsync(cancellationToken);
        return provider;
    }

    public async Task<Provider?> ChangeAsync(Guid id, ProviderSettings settings, CancellationToken cancellationToken)
    {
        if (await _database.Providers.FindAsync([id], cancellationToken) is not { } provider)
        {
            return null;
        }

        Apply(provider, settings);
        await _database.SaveChangesAsync(cancellationToken);
        return provider;
    }

    public async Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        var providers = await _database.Providers.OrderBy(provider => provider.CreatedAt).ToListAsync(cancellationToken);
        if (providers.Find(provider => provider.Id == id) is not { } removed)
        {
            return false;
        }

        _database.Providers.Remove(removed);
        if (removed.IsDefault)
        {
            providers.Find(provider => provider.Id != id)?.SetDefault(isDefault: true);
        }

        await _database.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetDefaultAsync(Guid id, CancellationToken cancellationToken)
    {
        var providers = await _database.Providers.ToListAsync(cancellationToken);
        if (!providers.Exists(provider => provider.Id == id))
        {
            return false;
        }

        providers.ForEach(provider => provider.SetDefault(provider.Id == id));
        await _database.SaveChangesAsync(cancellationToken);
        return true;
    }

    private void Apply(Provider provider, ProviderSettings settings) =>
        provider.Change(settings, settings.NewKey is null ? null : _keys.Protect(settings.NewKey));
}
