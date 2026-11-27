using System.Globalization;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Excel;

namespace EbaySellerTool.Api.Batches;

/// <summary>Presents a stored card as a sheet row, so Core parses and validates it exactly like an Excel row.</summary>
public static class BatchCardRows
{
    public static ListingRow ToListingRow(BatchCard card)
    {
        (ColumnDefinition Column, string? Value)[] values =
        [
            (ListingColumns.Sku, card.Sku),
            (ListingColumns.Title, card.Title),
            (ListingColumns.Game, card.Game),
            (ListingColumns.CardName, card.CardName),
            (ListingColumns.SetName, card.SetName),
            (ListingColumns.CardNumber, card.CardNumber),
            (ListingColumns.Rarity, card.Rarity),
            (ListingColumns.Language, card.Language),
            (ListingColumns.CardCondition, card.CardCondition),
            (ListingColumns.Quantity, card.Quantity.ToString(CultureInfo.InvariantCulture)),
            (ListingColumns.Price, card.Price?.ToString(CultureInfo.InvariantCulture)),
            (ListingColumns.Images, string.Join($" {ListingColumns.ImagePathSeparator} ", card.GetImagePaths())),
            (ListingColumns.StoreCategory, card.StoreCategory),
            (ListingColumns.CategoryId, card.CategoryId),
            (ListingColumns.Description, card.Description)
        ];

        // The card's database ID stands in for the sheet row number, so errors map straight back to the card.
        return new ListingRow(
            card.Id,
            values.ToDictionary(entry => entry.Column.Key, entry => entry.Value?.Trim() ?? string.Empty),
            new Dictionary<string, string>());
    }
}
