using Api.Data;
using Api.Lookups.Answers;
using Api.Lookups.Covers;
using Api.Lookups.Evidence;
using Api.Products;
using Api.Products.Types;
using Api.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Lookups;

internal sealed partial class RunLookup(
    LookupDbContext database,
    ProviderCaller providers,
    EvidenceCollector collector,
    PictureCollector pictures,
    CoverFinder covers,
    StoreProduct storeProduct,
    LookupProgress progress,
    TimeProvider time,
    IOptions<LookupOptions> options,
    ILogger<RunLookup> logger)
{
    private readonly LookupDbContext _database = database;
    private readonly ProviderCaller _providers = providers;
    private readonly EvidenceCollector _collector = collector;
    private readonly PictureCollector _pictures = pictures;
    private readonly CoverFinder _covers = covers;
    private readonly StoreProduct _storeProduct = storeProduct;
    private readonly LookupProgress _progress = progress;
    private readonly TimeProvider _time = time;
    private readonly string? _country = options.Value.Country;
    private readonly ILogger<RunLookup> _logger = logger;

    public async Task ExecuteAsync(Guid lookupId, CancellationToken cancellationToken)
    {
        var lookup = await _database.Lookups.FirstAsync(lookup => lookup.Id == lookupId, cancellationToken);
        lookup.Start(_time.GetUtcNow());
        await _database.SaveChangesAsync(cancellationToken);
        try
        {
            await AnswerAsync(lookup, cancellationToken);
        }
        catch (ProviderException exception)
        {
            LogProviderFailed(exception, lookup.Id);
            lookup.AddUsage(exception.Usage);
            lookup.Fail(exception.Message, _time.GetUtcNow());
        }
        finally
        {
            _progress.End(lookup.Id);
        }

        await _database.SaveChangesAsync(CancellationToken.None);
    }

    private async Task AnswerAsync(Lookup lookup, CancellationToken cancellationToken)
    {
        var question = ProductQuestion.Read(lookup.Question)!;
        var provider = await _database.Providers.AsNoTracking().FirstOrDefaultAsync(provider => provider.Id == lookup.ProviderId, cancellationToken)
            ?? throw new ProviderException("The provider was removed before this lookup started.");

        var expectedType = ProductTypes.Find(lookup.ExpectedType);
        var identified = await AskAsync<IdentifyAnswer>(lookup, LookupStep.Identify, provider, LookupTasks.Identify(question, expectedType, _country), cancellationToken);
        var product = identified.Content.Product;
        if (!identified.Content.Found || string.IsNullOrWhiteSpace(product.Model))
        {
            lookup.FindNothing(_time.GetUtcNow());
            return;
        }

        // The pages of the first answer are opened while the provider works on the second one.
        var codes = CodesToFind(question, product);
        var identifyingPages = _collector.CheckAsync(identified.Content.Sources, codes, cancellationToken);
        var type = expectedType ?? ProductTypes.Find(product.Type) ?? ProductTypes.General;
        var isAmbiguous = identified.Content.SeveralMatches && (question.Ean is null || type.SharesBarcodes);
        var found = new FoundProduct(question, product, type, isAmbiguous ? identified.Content.Versions ?? [] : null);
        if (!lookup.Refresh && await _storeProduct.FindKnownAsync(found, lookup.ExpectedType, cancellationToken) is { } known && !(found.NamesTheVersion && known.PartNumber.Length == 0))
        {
            var proof = EvidenceCollector.MergePages(product.Brand, await identifyingPages, identified.VisitedPages);
            await _storeProduct.LinkAsync(known, found, proof, cancellationToken);
            lookup.Answer(known.Id, _time.GetUtcNow());
            return;
        }

        var collected = await CollectAsync(lookup, provider, found, identified, identifyingPages, codes, cancellationToken);
        await StoreAsync(lookup, provider, found, collected, cancellationToken);
    }

    // A question that named the type is answered at once. Otherwise the attributes are a second question.
    private async Task<CollectedEvidence> CollectAsync(
        Lookup lookup,
        Provider provider,
        FoundProduct found,
        ProviderReply<IdentifyAnswer> identified,
        Task<IReadOnlyList<CheckedPage>> identifyingPages,
        IReadOnlyCollection<string> codes,
        CancellationToken cancellationToken)
    {
        var brand = found.Reported.Brand;
        if (identified.Content.Attributes is { } attributes)
        {
            _progress.Begin(lookup.Id, LookupStep.Check, lookup.Usage.Searches);
            return EvidenceCollector.Collect(brand, [], await identifyingPages, attributes, identified.VisitedPages) with { CoverPages = identified.Content.CoverPages ?? [] };
        }

        var task = LookupTasks.Specify(found.Question, found.Reported, found.Type, identified.Content.Sources, _country);
        var specified = await AskAsync<SpecifyAnswer>(lookup, LookupStep.Specify, provider, task, cancellationToken);
        _progress.Begin(lookup.Id, LookupStep.Check, lookup.Usage.Searches);
        var pages = await _collector.CheckAsync(specified.Content.Sources, codes, cancellationToken);
        return EvidenceCollector.Collect(brand, await identifyingPages, pages, specified.Content.Attributes, [.. identified.VisitedPages, .. specified.VisitedPages]) with { CoverPages = specified.Content.CoverPages ?? [] };
    }

    private async Task StoreAsync(Lookup lookup, Provider provider, FoundProduct found, CollectedEvidence collected, CancellationToken cancellationToken)
    {
        var record = new EvidenceRecord
        {
            LookupId = lookup.Id,
            Question = found.Question.Text,
            Pages = collected.Pages,
            Readings = collected.Readings,
            Images = found.Type.HasCover ? [] : await _pictures.CollectAsync(collected.Pictures, cancellationToken),
            Run = RunSoFar(lookup, provider),
        };
        var product = await _storeProduct.ExecuteAsync(found, record, _time.GetUtcNow(), cancellationToken);
        if (found.Type.Cover is { } rules)
        {
            lookup.Show(product.Id);
            await _database.SaveChangesAsync(cancellationToken);
            _progress.Begin(lookup.Id, LookupStep.Cover, lookup.Usage.Searches);
            var covers = await _covers.FindAsync(record, collected, rules, CoverSubject.Of(product, Verdict.On(product, found.Question)), provider, cancellationToken);
            lookup.AddUsage(covers.Usage);
            product.Illustrate(covers.Evidence with { Run = RunSoFar(lookup, provider) });
        }

        lookup.Answer(product.Id, _time.GetUtcNow());
    }

    private LookupRun RunSoFar(Lookup lookup, Provider provider)
    {
        var now = _time.GetUtcNow();
        return new LookupRun(provider.Name, provider.Model, now, (long)(now - lookup.StartedAt!.Value).TotalMilliseconds, lookup.Usage);
    }

    private static string[] CodesToFind(ProductQuestion question, ReportedProduct product) =>
        [.. product.Eans.Append(question.Ean).Append(product.PartNumber).Where(code => !string.IsNullOrWhiteSpace(code)).Distinct()!];

    private async Task<ProviderReply<T>> AskAsync<T>(Lookup lookup, LookupStep step, Provider provider, ProviderTask task, CancellationToken cancellationToken)
    {
        var searches = _progress.Begin(lookup.Id, step, lookup.Usage.Searches);
        var reply = await _providers.AskAsync<T>(provider, task, searches, cancellationToken);
        lookup.AddUsage(reply.Usage);
        return reply;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lookup {LookupId} failed at the provider.")]
    private partial void LogProviderFailed(Exception exception, Guid lookupId);
}
