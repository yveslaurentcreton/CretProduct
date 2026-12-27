using Api.Data;
using Api.Lookups.Answers;
using Api.Lookups.Evidence;
using Api.Products;
using Api.Products.Types;
using Microsoft.EntityFrameworkCore;

namespace Api.Lookups;

// What a question led to. Versions: those that the question fits, or null when it means exactly this product.
internal sealed record FoundProduct(ProductQuestion Question, ReportedProduct Reported, ProductType Type, IReadOnlyList<ProductVersion>? Versions)
{
    public string Name => Type.NameOf(Reported.Brand, Reported.Model);

    // Where versions share a barcode, the code on the product says which one it is. A stored product with another code
    // is another version; one without a code turns out to be this one.
    public bool NamesTheVersion => Type.SharesBarcodes && PartNumber.Match(Question.Text, Reported.PartNumber);
}

internal sealed class StoreProduct(LookupDbContext database)
{
    private readonly LookupDbContext _database = database;

    public async Task<Product> ExecuteAsync(FoundProduct found, EvidenceRecord evidence, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);
        var reported = found.Reported;
        var product = await FindKnownAsync(found, expectedType: null, cancellationToken)
            ?? await FindEarlierAnswerAsync(found, cancellationToken)
            ?? _database.Products.Add(new Product()).Entity;
        product.Describe(new ProductIdentity(found.Type.Key, found.Name, reported.Brand.Trim(), reported.Model.Trim(), reported.PartNumber.Trim()), evidence, now);
        await AddCodesAsync(product, await OwnBarcodesAsync(product, found, cancellationToken), cancellationToken);
        await AddCodesAsync(product, PartNumbersOf(reported), cancellationToken);
        await AddQuestionAsync(product, found, cancellationToken);
        await _database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return product;
    }

    // The question becomes one of the ways to a stored product, with the pages that show why.
    public async Task LinkAsync(Product product, FoundProduct found, IReadOnlyList<EvidencePage> proof, CancellationToken cancellationToken)
    {
        await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);
        product.AddPages(proof);
        await AddQuestionAsync(product, found, cancellationToken);
        await _database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    // A barcode belongs to one product. Two makers may use the same type number, so then the brand has to be the same as well.
    public async Task<Product?> FindKnownAsync(FoundProduct found, string? expectedType, CancellationToken cancellationToken)
    {
        var reported = found.Reported;
        var eans = EansOf(reported).Select(code => code.Value).ToList();
        var partNumber = PartNumber.Normalize(reported.PartNumber);
        var candidates = await _database.ProductCodes
            .Where(code => (code.Kind == ProductCodeKind.Ean && eans.Contains(code.Value)) || (code.Kind == ProductCodeKind.PartNumber && code.Value == partNumber))
            .Join(_database.Products, code => code.ProductId, product => product.Id, (code, product) => new { product.Id, product.Brand, product.PartNumber, product.Type, code.Kind })
            .Where(candidate => expectedType == null || candidate.Type == expectedType)
            .ToListAsync(cancellationToken);
        var known = candidates.Find(candidate => candidate.Kind == ProductCodeKind.Ean && !(found.NamesTheVersion && IsOtherCode(candidate.PartNumber, reported.PartNumber)))
            ?? candidates.Find(candidate => candidate.Kind == ProductCodeKind.PartNumber && PartNumber.Normalize(candidate.Brand) == PartNumber.Normalize(reported.Brand));
        return known is null ? null : await _database.Products.FirstAsync(product => product.Id == known.Id, cancellationToken);
    }

    // Some makers give one product several type numbers, so looking it up again may find another one. The same question
    // that leads to the same name is the same product, unless the question fits several versions.
    private async Task<Product?> FindEarlierAnswerAsync(FoundProduct found, CancellationToken cancellationToken)
    {
        if (found.Versions is not null)
        {
            return null;
        }

        var product = await _database.Products.FirstOrDefaultAsync(
            product => product.Codes.Any(code => code.Kind == ProductCodeKind.Question && code.Value == found.Question.Key && !code.IsAmbiguous),
            cancellationToken);
        return product is not null && PartNumber.Normalize(product.Name) == PartNumber.Normalize(found.Name) ? product : null;
    }

    // Under its own kind: only a barcode that a page shows is a barcode of the product.
    private async Task AddQuestionAsync(Product product, FoundProduct found, CancellationToken cancellationToken)
    {
        await RemoveElsewhereAsync(product, ProductCodeKind.Question, found.Question.Key, cancellationToken);
        product.AddCode(ProductCodeKind.Question, found.Question.Key, found.Versions);
        if (found.Question.Ean is { } ean && Verdict.IsProven(product, found.Question))
        {
            await AddCodesAsync(product, [(ProductCodeKind.Ean, ean)], cancellationToken);
        }
    }

    private async Task AddCodesAsync(Product product, IEnumerable<(ProductCodeKind Kind, string Value)> codes, CancellationToken cancellationToken)
    {
        foreach (var (kind, value) in codes)
        {
            await RemoveElsewhereAsync(product, kind, value, cancellationToken);
            product.AddCode(kind, value);
        }
    }

    // A barcode that several versions share stays with the one that had it first.
    private async Task<IReadOnlyList<(ProductCodeKind Kind, string Value)>> OwnBarcodesAsync(Product product, FoundProduct found, CancellationToken cancellationToken)
    {
        var eans = EansOf(found.Reported).ToList();
        if (!found.Type.SharesBarcodes)
        {
            return eans;
        }

        var values = eans.ConvertAll(ean => ean.Value);
        var taken = await _database.ProductCodes
            .Where(code => code.Kind == ProductCodeKind.Ean && values.Contains(code.Value) && code.ProductId != product.Id)
            .Select(code => code.Value)
            .ToListAsync(cancellationToken);
        return eans.FindAll(ean => !taken.Contains(ean.Value));
    }

    private static bool IsOtherCode(string known, string asked) => known.Length > 0 && !PartNumber.Match(known, asked);

    // A code leads to one product: the one it was found for last.
    private Task<int> RemoveElsewhereAsync(Product product, ProductCodeKind kind, string value, CancellationToken cancellationToken) => _database.ProductCodes
        .Where(code => code.Kind == kind && code.Value == value && code.ProductId != product.Id)
        .ExecuteDeleteAsync(cancellationToken);

    private static IEnumerable<(ProductCodeKind Kind, string Value)> EansOf(ReportedProduct reported) =>
        reported.Eans.Select(ean => Barcode.Normalize(ean.Trim())).OfType<string>().Distinct().Select(ean => (ProductCodeKind.Ean, ean));

    // People also ask for the number without its country version. That is a question, because it names more than this product.
    private static IEnumerable<(ProductCodeKind Kind, string Value)> PartNumbersOf(ReportedProduct reported)
    {
        var partNumber = PartNumber.Normalize(reported.PartNumber);
        if (partNumber.Length == 0)
        {
            return [];
        }

        var withoutVersion = PartNumber.WithoutVersion(reported.PartNumber.Trim()).ToUpperInvariant();
        return [(ProductCodeKind.PartNumber, partNumber), (ProductCodeKind.Question, withoutVersion)];
    }
}
