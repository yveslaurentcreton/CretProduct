using Api.Data;
using Api.Lookups.Evidence;
using Api.Products;
using Microsoft.EntityFrameworkCore;

namespace Api.Lookups.Documents;

// Builds the document from the evidence, the corrections and the attribute list of today, each time it is read.
internal sealed class LookupDocuments(LookupDbContext database, LookupProgress progress)
{
    private readonly LookupDbContext _database = database;
    private readonly LookupProgress _progress = progress;

    public async Task<LookupDocument?> FindAsync(Guid lookupId, CancellationToken cancellationToken)
    {
        var lookup = await _database.Lookups.AsNoTracking().FirstOrDefaultAsync(lookup => lookup.Id == lookupId, cancellationToken);
        return lookup is null ? null : await BuildAsync(lookup, cancellationToken);
    }

    // The answer of the lookup that found what is stored about the product.
    public async Task<LookupDocument?> FindForProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        var product = await _database.Products.AsNoTracking().FirstOrDefaultAsync(product => product.Id == productId, cancellationToken);
        return product is null ? null : await FindAsync(product.Evidence.LookupId, cancellationToken);
    }

    private async Task<LookupDocument> BuildAsync(Lookup lookup, CancellationToken cancellationToken)
    {
        var product = lookup.ProductId is null
            ? null
            : await _database.Products.AsNoTracking().FirstAsync(product => product.Id == lookup.ProductId, cancellationToken);
        var question = ProductQuestion.Read(lookup.Question)!;
        var verdict = product is null ? null : Verdict.On(product, question);
        return new LookupDocument
        {
            Id = lookup.Id,
            Status = StatusOf(lookup, verdict),
            Query = lookup.Question,
            FromStorage = lookup.IsFromStorage,
            Progress = lookup.State == LookupState.Running ? _progress.Find(lookup.Id) : null,
            Doubts = verdict?.Doubts ?? [],
            Error = lookup.Failure,
            Product = product?.ToSection(verdict!),
            Versions = product is null ? [] : await ReadVersionsAsync(product, question, cancellationToken),
            Attributes = verdict?.Attributes.Select(attribute => attribute.ToSection()).ToList() ?? [],
            Images = product?.ToImageSections() ?? [],
            Sources = product?.Evidence.Pages.Select(page => page.ToSection(product)).ToList() ?? [],
            Run = product?.Evidence.Run.ToSection() ?? lookup.ToRunSection(),
        };
    }

    private async Task<IReadOnlyList<VersionSection>> ReadVersionsAsync(Product product, ProductQuestion question, CancellationToken cancellationToken)
    {
        var versions = product.Codes.FirstOrDefault(code => code.IsAmbiguous && code.Value == question.Key)?.Versions ?? [];
        if (versions.Count == 0)
        {
            return [];
        }

        // A barcode that several versions share does not tell them apart.
        var barcodes = versions.Select(version => Barcode.Normalize(version.Ean)).ToList();
        var ownBarcodes = barcodes.Where(ean => ean is not null && ean != question.Ean && barcodes.Count(other => other == ean) == 1).ToList();
        var partNumbers = versions.Select(version => PartNumber.Normalize(version.PartNumber)).Where(partNumber => partNumber.Length > 0).ToList();
        var stored = await _database.ProductCodes.AsNoTracking()
            .Where(code => (code.Kind == ProductCodeKind.PartNumber && partNumbers.Contains(code.Value)) || (code.Kind == ProductCodeKind.Ean && ownBarcodes.Contains(code.Value)))
            .Select(code => new { code.Value, code.ProductId })
            .ToListAsync(cancellationToken);
        var products = stored.DistinctBy(code => code.Value).ToDictionary(code => code.Value, code => code.ProductId);
        return
        [
            .. versions.Zip(barcodes, (version, barcode) =>
            {
                var ownBarcode = ownBarcodes.Contains(barcode) ? barcode : null;
                var partNumber = version.PartNumber.Trim();
                return new VersionSection
                {
                    Name = version.Name.Trim(),
                    Mpn = partNumber.Length == 0 ? null : partNumber,
                    Ean = barcode,
                    Query = partNumber.Length > 0 ? partNumber : ownBarcode ?? $"{product.Name} {version.Name.Trim()}",
                    ProductId = Find(PartNumber.Normalize(partNumber)) ?? Find(ownBarcode),
                };
            }),
        ];

        Guid? Find(string? code) => code is not null && products.TryGetValue(code, out var id) ? id : null;
    }

    private static LookupStatus StatusOf(Lookup lookup, Verdict? verdict) => lookup.State switch
    {
        LookupState.Queued => LookupStatus.Queued,
        LookupState.Running => LookupStatus.Running,
        LookupState.NotFound => LookupStatus.NotFound,
        LookupState.Failed => LookupStatus.Failed,
        _ => verdict?.Doubts.Count == 0 ? LookupStatus.Found : LookupStatus.Uncertain,
    };
}
