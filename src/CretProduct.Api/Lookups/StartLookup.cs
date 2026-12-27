using Api.Data;
using Api.Products;
using Api.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Lookups;

internal sealed record StartLookupRequest(string Query, string? Type, bool Refresh, Guid? ProviderId);

internal abstract record StartLookupOutcome
{
    private StartLookupOutcome()
    {
    }

    public sealed record Answered(Guid LookupId) : StartLookupOutcome;

    public sealed record Started(Guid LookupId) : StartLookupOutcome;

    public sealed record NotAQuestion : StartLookupOutcome;

    public sealed record NoProvider : StartLookupOutcome;

    public sealed record MaximumReached(int Maximum) : StartLookupOutcome;
}

internal sealed class StartLookup(LookupDbContext database, LookupQueue queue, StartLookupGate gate, TimeProvider time, IOptions<LookupOptions> options)
{
    // A product may appear on the web later, so "not found" does not hold for ever.
    private static readonly TimeSpan NotFoundHolds = TimeSpan.FromDays(7);

    private readonly LookupDbContext _database = database;
    private readonly LookupQueue _queue = queue;
    private readonly StartLookupGate _gate = gate;
    private readonly TimeProvider _time = time;
    private readonly int _maximumPerDay = options.Value.MaximumPerDay;

    public async Task<StartLookupOutcome> ExecuteAsync(StartLookupRequest request, CancellationToken cancellationToken)
    {
        if (ProductQuestion.Read(request.Query) is not { } question)
        {
            return new StartLookupOutcome.NotAQuestion();
        }

        using (await _gate.EnterAsync(cancellationToken))
        {
            if (await FindUnfinishedAsync(question, cancellationToken) is { } unfinished)
            {
                return new StartLookupOutcome.Started(unfinished);
            }

            if (!request.Refresh && await AnswerFromStorageAsync(question, request.Type, cancellationToken) is { } answered)
            {
                return new StartLookupOutcome.Answered(answered);
            }

            return await QueueAsync(question, request, cancellationToken);
        }
    }

    private async Task<StartLookupOutcome> QueueAsync(ProductQuestion question, StartLookupRequest request, CancellationToken cancellationToken)
    {
        var provider = await _database.Providers.AsNoTracking()
            .FirstOrDefaultAsync(provider => request.ProviderId == null ? provider.IsDefault : provider.Id == request.ProviderId, cancellationToken);
        if (provider is null)
        {
            return new StartLookupOutcome.NoProvider();
        }

        var now = _time.GetUtcNow();
        if (await _database.Lookups.CountPaidSinceAsync(now.AddDays(-1), cancellationToken) >= _maximumPerDay)
        {
            return new StartLookupOutcome.MaximumReached(_maximumPerDay);
        }

        var lookup = Lookup.Queue(question, request.Type, request.Refresh, provider, now);
        _database.Lookups.Add(lookup);
        await _database.SaveChangesAsync(cancellationToken);
        _queue.Add(lookup.Id);
        return new StartLookupOutcome.Started(lookup.Id);
    }

    private async Task<Guid?> FindUnfinishedAsync(ProductQuestion question, CancellationToken cancellationToken) => await _database.Lookups
        .Where(lookup => lookup.QuestionKey == question.Key && (lookup.State == LookupState.Queued || lookup.State == LookupState.Running))
        .Select(lookup => (Guid?)lookup.Id)
        .FirstOrDefaultAsync(cancellationToken);

    // A product that is stored as another type than the expected one does not have the lines that are asked for.
    private async Task<Guid?> AnswerFromStorageAsync(ProductQuestion question, string? expectedType, CancellationToken cancellationToken)
    {
        var partNumber = PartNumber.Normalize(question.Text);
        var productId = await _database.ProductCodes
            .Where(code => (code.Kind == ProductCodeKind.Ean && code.Value == question.Ean)
                || (code.Kind == ProductCodeKind.Question && code.Value == question.Key)
                || (code.Kind == ProductCodeKind.PartNumber && code.Value == partNumber))
            .Where(code => expectedType == null || _database.Products.Any(product => product.Id == code.ProductId && product.Type == expectedType))
            .Select(code => (Guid?)code.ProductId)
            .FirstOrDefaultAsync(cancellationToken);
        if (productId is null)
        {
            return await FindRecentNotFoundAsync(question, cancellationToken);
        }

        var lookup = Lookup.FromStorage(question, productId.Value, _time.GetUtcNow());
        _database.Lookups.Add(lookup);
        await _database.SaveChangesAsync(cancellationToken);
        return lookup.Id;
    }

    private async Task<Guid?> FindRecentNotFoundAsync(ProductQuestion question, CancellationToken cancellationToken)
    {
        var oldest = _time.GetUtcNow() - NotFoundHolds;
        return await _database.Lookups
            .Where(lookup => lookup.QuestionKey == question.Key && lookup.State == LookupState.NotFound && lookup.CreatedAt >= oldest)
            .Select(lookup => (Guid?)lookup.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
