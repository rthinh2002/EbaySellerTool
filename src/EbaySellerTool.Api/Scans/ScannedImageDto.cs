namespace EbaySellerTool.Api.Scans;

/// <param name="ImageFile">The card image's file name in the workspace; pass it back to read or add the card.</param>
public sealed record ScannedImageDto(string ImageFile, int Width, int Height);
