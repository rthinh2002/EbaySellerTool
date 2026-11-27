using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Validation;

namespace EbaySellerTool.Api.Batches;

/// <param name="Listing">The card as it would be listed, or null when its details couldn't be parsed.</param>
public sealed record CardEvaluation(CardStatus Status, IReadOnlyList<ValidationError> Errors, CardListing? Listing);
