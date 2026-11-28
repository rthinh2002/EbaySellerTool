using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Runs;
using EbaySellerTool.Core.Listing;

namespace EbaySellerTool.Tests.Api;

public class RunOutcomeRecorderTests
{
    private static readonly DateTimeOffset ListedAt = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    private readonly ListingRun _run = new();
    private readonly BatchCard _card = new() { Id = 7, Position = 1, Sku = "OGN-006-COMMON-NM", CardName = "Flame Chompers" };

    [Fact]
    public void Record_ListedOutcome_CopiesListingOntoCard()
    {
        Record(new ListingOutcome { RowNumber = 7, Status = ListingStatus.Listed, ListingId = "111", OfferId = "222" });

        Assert.Equal("111", _card.ListingId);
        Assert.Equal("222", _card.OfferId);
        Assert.Equal(ListedAt, _card.ListedAt);
        Assert.Equal(7, Assert.Single(_run.Items).BatchCardId);
    }

    [Fact]
    public void Record_FailedOutcome_KeepsCardUnlistedAndSavesErrors()
    {
        Record(new ListingOutcome { RowNumber = 7, Status = ListingStatus.Failed, Errors = ["Invalid price", "Missing Game"] });

        Assert.Null(_card.ListingId);
        Assert.Equal("Invalid price\nMissing Game", Assert.Single(_run.Items).Errors);
    }

    [Fact]
    public void Record_InvalidOutcomeWithoutSku_TakesSkuAndNameFromCard()
    {
        Record(new ListingOutcome { RowNumber = 7, Status = ListingStatus.Invalid, Errors = ["Price: Required."] });

        var item = Assert.Single(_run.Items);
        Assert.Equal("OGN-006-COMMON-NM", item.Sku);
        Assert.Equal("Flame Chompers", item.Title);
    }

    [Fact]
    public void Record_FailedRevision_KeepsExistingListing()
    {
        _card.ListingId = "111";

        Record(new ListingOutcome { RowNumber = 7, Status = ListingStatus.Failed, Errors = ["Invalid price"] });

        Assert.Equal("111", _card.ListingId);
        Assert.Null(_card.ListedAt);
    }

    private void Record(ListingOutcome outcome) => RunOutcomeRecorder.Record(_run, [_card], [outcome], ListedAt);
}
