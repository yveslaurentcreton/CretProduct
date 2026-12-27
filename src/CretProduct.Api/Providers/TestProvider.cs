using System.Diagnostics;
using Api.Data;
using Api.Lookups.Answers;

namespace Api.Providers;

internal sealed record ProviderTestResult(bool Succeeded, string? Error, long DurationMs, ProviderUsage Usage);

// One small question that can only be answered by searching the web, in a fixed form: the two things a lookup needs.
internal sealed class TestProvider(LookupDbContext database, ProviderCaller caller)
{
    private readonly LookupDbContext _database = database;
    private readonly ProviderCaller _caller = caller;

    public async Task<ProviderTestResult?> ExecuteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await _database.Providers.FindAsync([id], cancellationToken) is not { } provider)
        {
            return null;
        }

        var watch = Stopwatch.StartNew();
        try
        {
            var reply = await _caller.AskAsync<TestAnswer>(provider, Question(), new Progress<int>(), cancellationToken);
            var hasSearched = reply.Usage.Searches > 0;
            return new ProviderTestResult(hasSearched, hasSearched ? null : "The provider answered without searching the web.", watch.ElapsedMilliseconds, reply.Usage);
        }
        catch (ProviderException exception)
        {
            return new ProviderTestResult(Succeeded: false, exception.Message, watch.ElapsedMilliseconds, exception.Usage);
        }
    }

    private static ProviderTask Question() => new(
        "test",
        "Search the web once and answer in the given form.",
        "Which organisation issues the barcode standard GTIN, and at which web address?",
        JsonSchema.Object(("organisation", JsonSchema.Text()), ("address", JsonSchema.Text())),
        Country: null);

    private sealed record TestAnswer(string Organisation, string Address);
}
