namespace EbaySellerTool.Api.Scans;

/// <param name="Error">Why no cards were found on this scan; null when it split fine.</param>
public sealed record ScanResultDto(string ScanName, string? Error, IReadOnlyList<ScannedImageDto> Cards);
