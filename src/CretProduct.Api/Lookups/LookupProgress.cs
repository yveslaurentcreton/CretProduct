using System.Collections.Concurrent;

namespace Api.Lookups;

internal enum LookupStep
{
    Identify,
    Specify,
    Check,
    Cover,
}

internal sealed record ProgressEntry(LookupStep Step, int Searches);

// How far the running lookups are. It is worth nothing after a restart, so it is not stored.
internal sealed class LookupProgress
{
    private readonly ConcurrentDictionary<Guid, ProgressEntry> _entries = new();

    public ProgressEntry? Find(Guid lookupId) => _entries.GetValueOrDefault(lookupId);

    public IProgress<int> Begin(Guid lookupId, LookupStep step, int earlierSearches)
    {
        _entries[lookupId] = new ProgressEntry(step, earlierSearches);
        return new Searches(this, lookupId, step, earlierSearches);
    }

    public void End(Guid lookupId) => _entries.TryRemove(lookupId, out _);

    private sealed class Searches(LookupProgress progress, Guid lookupId, LookupStep step, int earlier) : IProgress<int>
    {
        public void Report(int value) => progress._entries[lookupId] = new ProgressEntry(step, earlier + value);
    }
}
