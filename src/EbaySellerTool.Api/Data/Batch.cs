namespace EbaySellerTool.Api.Data;

/// <summary>A group of cards being prepared for listing; replaces one Excel sheet.</summary>
public sealed class Batch
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public List<BatchCard> Cards { get; set; } = [];
}
