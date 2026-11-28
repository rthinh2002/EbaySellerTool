using System.Collections.Concurrent;
using EbaySellerTool.Core.Listing;

namespace EbaySellerTool.Api.Runs;

/// <summary>Live progress of running runs. It is only needed while a run is going, so it isn't stored in the database.</summary>
public sealed class RunProgressStore
{
    private readonly ConcurrentDictionary<int, ListingProgress> _progressByRunId = new();

    public IProgress<ListingProgress> ReporterFor(int runId) => new Reporter(this, runId);

    public ListingProgress? Find(int runId) => _progressByRunId.TryGetValue(runId, out var progress) ? progress : null;

    public void Remove(int runId) => _progressByRunId.TryRemove(runId, out _);

    // Progress<T> would post reports to the thread pool, where they can arrive out of order; this records them in place.
    private sealed class Reporter(RunProgressStore store, int runId) : IProgress<ListingProgress>
    {
        public void Report(ListingProgress value) => store._progressByRunId[runId] = value;
    }
}
