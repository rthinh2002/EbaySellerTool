using EbaySellerTool.Core.Listing;

namespace EbaySellerTool.Api.Data;

/// <summary>What happened to one card in a listing run; a database copy of Core's ListingOutcome.</summary>
public sealed class ListingRunItem
{
    private const char MessageSeparator = '\n';

    public int Id { get; set; }
    public int ListingRunId { get; set; }
    public int? BatchCardId { get; set; }
    public string? Sku { get; set; }
    public string? Title { get; set; }
    public ListingStatus Status { get; set; }
    public string? ListingId { get; set; }
    public string? OfferId { get; set; }

    /// <summary>The error messages, one per line; see <see cref="JoinMessages"/>.</summary>
    public string? Errors { get; set; }

    /// <summary>The warning messages, one per line; see <see cref="JoinMessages"/>.</summary>
    public string? Warnings { get; set; }

    /// <returns>The messages stored in one column, or null when there are none.</returns>
    public static string? JoinMessages(IReadOnlyList<string> messages) =>
        messages.Count == 0 ? null : string.Join(MessageSeparator, messages);

    public IReadOnlyList<string> GetErrors() => SplitMessages(Errors);

    public IReadOnlyList<string> GetWarnings() => SplitMessages(Warnings);

    private static IReadOnlyList<string> SplitMessages(string? messages) =>
        messages?.Split(MessageSeparator, StringSplitOptions.RemoveEmptyEntries) ?? [];
}
