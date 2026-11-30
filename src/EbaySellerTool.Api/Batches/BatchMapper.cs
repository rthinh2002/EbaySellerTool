using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Descriptions;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Validation;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Batches;

public sealed class BatchMapper(IListingDescriptionBuilder descriptionBuilder, IOptions<EbayOptions> ebayOptions)
{
    private readonly EbayOptions _ebay = ebayOptions.Value;

    public BatchDetailsDto ToDetails(Batch batch, IReadOnlyDictionary<int, CardEvaluation> evaluations) => new(
        batch.Id,
        batch.Name,
        batch.UpdatedAt,
        [.. batch.Cards.OrderBy(card => card.Position).Select(card => ToCard(card, evaluations[card.Id]))]);

    public static BatchSummaryDto ToSummary(Batch batch, IReadOnlyDictionary<int, CardEvaluation> evaluations)
    {
        var statuses = batch.Cards.Select(card => evaluations[card.Id].Status).ToList();

        return new BatchSummaryDto(
            batch.Id,
            batch.Name,
            statuses.Count,
            statuses.Count(status => status == CardStatus.Ready),
            statuses.Count(status => status == CardStatus.NeedsAttention),
            statuses.Count(status => status == CardStatus.Listed),
            batch.UpdatedAt);
    }

    private CardDto ToCard(BatchCard card, CardEvaluation evaluation) => new(
        card.Id,
        card.Position,
        card.Sku,
        card.Title,
        card.Game,
        card.CardName,
        card.SetName,
        card.CardNumber,
        card.Rarity,
        card.Language,
        card.CardCondition,
        card.Price,
        card.Quantity,
        card.StoreCategory,
        card.CategoryId,
        card.Description,
        card.GetImagePaths().Count,
        card.ListingId,
        card.ListingId is null ? null : EbayListingUrls.ForListing(card.ListingId, _ebay),
        evaluation.Status,
        ToErrors(evaluation.Errors),
        evaluation.Listing is null ? null : ToPreview(evaluation.Listing),
        PriceSuggestionDto.For(card, _ebay));

    public static IReadOnlyList<CardErrorDto> ToErrors(IEnumerable<ValidationError> errors) =>
        [.. errors.Select(error => new CardErrorDto(error.Column, error.Message))];

    private CardPreviewDto ToPreview(CardListing listing) => new(
        listing.Sku,
        listing.Title,
        listing.Condition.ToDisplayName(),
        descriptionBuilder.Build(listing));
}
