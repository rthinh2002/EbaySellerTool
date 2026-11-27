namespace EbaySellerTool.Api.Batches;

/// <summary>How the card will appear on eBay: generated SKU and title, condition and description HTML.</summary>
public sealed record CardPreviewDto(string Sku, string Title, string Condition, string DescriptionHtml);
