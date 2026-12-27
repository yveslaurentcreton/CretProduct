using Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Lookups;

internal sealed partial class LookupWorker(LookupQueue queue, IServiceScopeFactory scopes, TimeProvider time, IOptions<LookupOptions> options, ILogger<LookupWorker> logger)
    : BackgroundService
{
    private readonly LookupQueue _queue = queue;
    private readonly IServiceScopeFactory _scopes = scopes;
    private readonly TimeProvider _time = time;
    private readonly int _maximumAtOnce = options.Value.MaximumAtOnce;
    private readonly ILogger<LookupWorker> _logger = logger;

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await CloseInterruptedAsync(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(0, _maximumAtOnce).Select(_ => WorkAsync(stoppingToken)));

    // The provider's answer to a lookup from before a restart is lost, and asking again costs money: that is for the user to decide.
    private async Task CloseInterruptedAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LookupDbContext>();
        var interrupted = await database.Lookups
            .Where(lookup => lookup.State == LookupState.Queued || lookup.State == LookupState.Running)
            .ToListAsync(cancellationToken);
        interrupted.ForEach(lookup => lookup.Fail(LookupFailures.Interrupted, _time.GetUtcNow()));
        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task WorkAsync(CancellationToken stoppingToken)
    {
        await foreach (var lookupId in _queue.ReadAllAsync(stoppingToken))
        {
            await using var scope = _scopes.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<RunLookup>().ExecuteAsync(lookupId, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                LogFailed(exception, lookupId);
                await FailAsync(lookupId, stoppingToken);
            }
        }
    }

    // With a context of its own: the one of the failed lookup may hold what could not be stored.
    private async Task FailAsync(Guid lookupId, CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LookupDbContext>();
        var lookup = await database.Lookups.FirstAsync(lookup => lookup.Id == lookupId, cancellationToken);
        lookup.Fail(LookupFailures.Internal, _time.GetUtcNow());
        await database.SaveChangesAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Lookup {LookupId} failed.")]
    private partial void LogFailed(Exception exception, Guid lookupId);
}
