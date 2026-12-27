using System.Threading.Channels;

namespace Api.Lookups;

internal sealed class LookupQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>();

    public void Add(Guid lookupId) => _channel.Writer.TryWrite(lookupId);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken) => _channel.Reader.ReadAllAsync(cancellationToken);
}
