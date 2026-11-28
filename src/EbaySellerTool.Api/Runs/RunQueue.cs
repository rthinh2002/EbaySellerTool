using System.Threading.Channels;

namespace EbaySellerTool.Api.Runs;

/// <summary>Runs waiting for the background worker, which takes them one at a time.</summary>
public sealed class RunQueue
{
    private readonly Channel<QueuedRun> _channel =
        Channel.CreateUnbounded<QueuedRun>(new UnboundedChannelOptions { SingleReader = true });

    public ValueTask EnqueueAsync(QueuedRun run, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(run, cancellationToken);

    public IAsyncEnumerable<QueuedRun> ReadAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
