namespace EbaySellerTool.Core.Listing;

/// <param name="CompletedCards">Cards whose batch of 25 has been through every step.</param>
/// <param name="CurrentStep">The step now running, e.g. "Uploading images".</param>
public sealed record ListingProgress(int CompletedCards, int TotalCards, string CurrentStep);
