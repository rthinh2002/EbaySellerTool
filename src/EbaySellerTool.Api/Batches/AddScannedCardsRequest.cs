namespace EbaySellerTool.Api.Batches;

public sealed record AddScannedCardsRequest(IReadOnlyList<ScannedCardInput> Cards);
