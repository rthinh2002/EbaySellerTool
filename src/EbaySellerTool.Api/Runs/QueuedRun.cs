namespace EbaySellerTool.Api.Runs;

/// <param name="CardIds">The cards chosen when the run was started; they are validated again when it runs.</param>
public sealed record QueuedRun(int RunId, IReadOnlyList<int> CardIds);
