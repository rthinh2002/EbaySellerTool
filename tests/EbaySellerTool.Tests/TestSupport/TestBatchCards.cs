using EbaySellerTool.Api.Data;

namespace EbaySellerTool.Tests.TestSupport;

internal static class TestBatchCards
{
    /// <summary>A card with every required field filled in; its SKU is generated from the card number.</summary>
    public static BatchCard Complete(int id, string imagePath, string cardNumber = "OGN-006") => new()
    {
        Id = id,
        Position = id,
        Game = "Riftbound",
        CardName = "Flame Chompers",
        CardNumber = cardNumber,
        Rarity = "Common",
        CardCondition = "NM",
        Price = 1.5m,
        Quantity = 1,
        ImagePaths = imagePath,
        UpdatedAt = DateTimeOffset.UnixEpoch
    };
}
