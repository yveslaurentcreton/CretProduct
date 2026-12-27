using Api.Lookups;
using Api.Lookups.Evidence;
using Api.Products;
using Api.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Api.Data;

internal sealed class LookupConfiguration : IEntityTypeConfiguration<Lookup>
{
    public void Configure(EntityTypeBuilder<Lookup> builder)
    {
        builder.Property(lookup => lookup.State).HasConversion<string>();
        builder.ComplexProperty(lookup => lookup.Usage);
        builder.HasIndex(lookup => lookup.QuestionKey);
        builder.HasIndex(lookup => lookup.CreatedAt);
        builder.HasOne<Product>().WithMany().HasForeignKey(lookup => lookup.ProductId);
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(product => product.Evidence).HasConversion<JsonConverter<EvidenceRecord>>();
        builder.Property(product => product.ChosenImage).HasConversion<JsonConverter<ChosenImage>>();
        builder.Ignore(product => product.Eans);
        builder.Ignore(product => product.ExactCodes);
        builder.HasMany(product => product.Codes).WithOne().HasForeignKey(code => code.ProductId);
        builder.HasMany(product => product.Corrections).WithOne().HasForeignKey(correction => correction.ProductId);
        builder.Navigation(product => product.Codes).AutoInclude();
        builder.Navigation(product => product.Corrections).AutoInclude();
    }
}

internal sealed class ProductCodeConfiguration : IEntityTypeConfiguration<ProductCode>
{
    // The list is replaced as a whole and never changed in place.
    private static readonly ValueComparer<IReadOnlyList<ProductVersion>> SameVersions = new(
        (left, right) => ReferenceEquals(left, right) || (left != null && right != null && left.SequenceEqual(right)),
        versions => versions.Count,
        versions => versions);

    public void Configure(EntityTypeBuilder<ProductCode> builder)
    {
        builder.HasKey(code => new { code.Kind, code.Value });
        builder.Property(code => code.Kind).HasConversion<string>();
        builder.Property(code => code.Versions).HasConversion(new JsonConverter<IReadOnlyList<ProductVersion>>(), SameVersions).HasDefaultValueSql("'[]'");
    }
}

internal sealed class CorrectionConfiguration : IEntityTypeConfiguration<Correction>
{
    public void Configure(EntityTypeBuilder<Correction> builder)
    {
        builder.ToTable("Corrections");
        builder.HasKey(correction => new { correction.ProductId, correction.Key });
    }
}

internal sealed class ProviderConfiguration : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        builder.Property(provider => provider.Kind).HasConversion<string>();
        builder.Property(provider => provider.Effort).HasConversion<string>();
    }
}
