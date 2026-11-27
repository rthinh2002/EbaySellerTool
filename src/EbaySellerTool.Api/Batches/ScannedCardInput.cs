namespace EbaySellerTool.Api.Batches;

/// <param name="ImageFile">File name of a card image cut from a scan (as returned by the scan upload), not a path.</param>
public sealed record ScannedCardInput(
    string ImageFile,
    string? Game,
    string? CardName,
    string? SetName,
    string? CardNumber,
    string? Rarity,
    string? Language);
