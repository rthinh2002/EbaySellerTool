using EbaySellerTool.Core.Recognition;

namespace EbaySellerTool.Api.Scans;

public sealed record RecognitionResultDto(RecognizedCard? Card, string? Error);
