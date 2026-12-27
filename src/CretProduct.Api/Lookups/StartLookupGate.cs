namespace Api.Lookups;

// One start at a time, so two requests at once can neither pass the daily maximum nor pay twice for the same question.
internal sealed class StartLookupGate : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1);

    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        return new Exit(_semaphore);
    }

    public void Dispose() => _semaphore.Dispose();

    private sealed class Exit(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose() => semaphore.Release();
    }
}
