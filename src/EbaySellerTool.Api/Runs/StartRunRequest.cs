namespace EbaySellerTool.Api.Runs;

/// <param name="CardIds">Cards to list or revise; when omitted, every ready card in the batch.</param>
public sealed record StartRunRequest(bool IsDryRun, IReadOnlyList<int>? CardIds);
