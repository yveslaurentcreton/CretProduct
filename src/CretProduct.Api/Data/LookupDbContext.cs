using Api.Lookups;
using Api.Products;
using Api.Providers;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

internal sealed class LookupDbContext(DbContextOptions<LookupDbContext> options) : DbContext(options)
{
    public DbSet<Lookup> Lookups => Set<Lookup>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductCode> ProductCodes => Set<ProductCode>();

    public DbSet<Provider> Providers => Set<Provider>();

    // SQLite cannot sort or compare a date with an offset.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UnixMillisecondsConverter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyConfigurationsFromAssembly(typeof(LookupDbContext).Assembly);
}
