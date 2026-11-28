using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Runs;
using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Core.Ebay.Stores;
using EbaySellerTool.Core.Import;
using EbaySellerTool.Core.Listing;
using EbaySellerTool.Core.Listing.DryRun;
using EbaySellerTool.Core.Validation;
using EbaySellerTool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace EbaySellerTool.Tests.Api;

public sealed class RunExecutorTests : IDisposable
{
    private const int BatchId = 1;
    private const int RunId = 10;

    private readonly TemporaryDirectory _directory = new();
    private readonly ServiceProvider _services = TestSettings.CreateCoreServices();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 11, 28, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeListingService _listingService = new();
    private readonly FakeStoreCategoryCatalog _storeCategoryCatalog = new();
    private readonly SellerToolDbContext _db;
    private readonly string _imagePath;

    public RunExecutorTests()
    {
        _db = new SellerToolDbContext(new DbContextOptionsBuilder<SellerToolDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        _imagePath = _directory.CreateFile("card.jpg");
    }

    [Fact]
    public async Task ExecuteAsync_LiveRun_ListsCardsAndFinishes()
    {
        await SeedAsync(isDryRun: false, TestBatchCards.Complete(1, _imagePath));

        await ExecuteAsync(cardIds: [1]);

        var run = await LoadRunAsync();
        Assert.Equal(RunStatus.Finished, run.Status);
        Assert.Equal(ListingStatus.Listed, Assert.Single(run.Items).Status);
        Assert.Equal("listing-1", (await _db.BatchCards.SingleAsync()).ListingId);
        Assert.Equal(1, _storeCategoryCatalog.RefreshCount);
    }

    [Fact]
    public async Task ExecuteAsync_DryRun_SavesPlanWithoutCallingEbay()
    {
        await SeedAsync(isDryRun: true, TestBatchCards.Complete(1, _imagePath));

        await ExecuteAsync(cardIds: [1]);

        var run = await LoadRunAsync();
        Assert.Equal(ListingStatus.DryRun, Assert.Single(run.Items).Status);
        Assert.Contains("OGN-006-COMMON-NM", run.DryRunPlan);
        Assert.Empty(_listingService.ListedSkus);
        Assert.Null((await _db.BatchCards.SingleAsync()).ListingId);
    }

    [Fact]
    public async Task ExecuteAsync_CardBrokenAfterQueueing_RecordsInvalidAndListsTheRest()
    {
        var brokenCard = TestBatchCards.Complete(2, _imagePath, cardNumber: "OGN-007");
        brokenCard.Price = null;
        await SeedAsync(isDryRun: false, TestBatchCards.Complete(1, _imagePath), brokenCard);

        await ExecuteAsync(cardIds: [1, 2]);

        var items = (await LoadRunAsync()).Items.OrderBy(item => item.BatchCardId).ToList();
        Assert.Equal([ListingStatus.Listed, ListingStatus.Invalid], items.Select(item => item.Status));
        Assert.Contains("Price", items[1].Errors);
        Assert.Equal(["OGN-006-COMMON-NM"], _listingService.ListedSkus);
    }

    [Fact]
    public async Task ExecuteAsync_NotSignedIn_FailsRunWithMessage()
    {
        _listingService.SignInError = "Not signed in to eBay Production.";
        await SeedAsync(isDryRun: false, TestBatchCards.Complete(1, _imagePath));

        await ExecuteAsync(cardIds: [1]);

        var run = await LoadRunAsync();
        Assert.Equal(RunStatus.Failed, run.Status);
        Assert.Equal("Not signed in to eBay Production.", run.Error);
        Assert.NotNull(run.FinishedAt);
    }

    [Fact]
    public async Task ExecuteAsync_StoreCategoryRefreshFails_StillListsCards()
    {
        _storeCategoryCatalog.SignInError = "Your eBay sign-in doesn't include access to your Store.";
        await SeedAsync(isDryRun: false, TestBatchCards.Complete(1, _imagePath));

        await ExecuteAsync(cardIds: [1]);

        Assert.Equal(RunStatus.Finished, (await LoadRunAsync()).Status);
        Assert.Equal(["OGN-006-COMMON-NM"], _listingService.ListedSkus);
    }

    public void Dispose()
    {
        _db.Dispose();
        _services.Dispose();
        _directory.Dispose();
    }

    private async Task SeedAsync(bool isDryRun, params BatchCard[] cards)
    {
        _db.Batches.Add(new Batch { Id = BatchId, Name = "Test batch", Cards = [.. cards] });
        _db.ListingRuns.Add(new ListingRun { Id = RunId, BatchId = BatchId, IsDryRun = isDryRun, Status = RunStatus.Queued });
        await _db.SaveChangesAsync();
    }

    private Task ExecuteAsync(IReadOnlyList<int> cardIds)
    {
        var executor = new RunExecutor(
            _db,
            new BatchEvaluator(_services.GetRequiredService<ICardListingParser>(), _services.GetRequiredService<ICardListingValidator>()),
            _listingService,
            _services.GetRequiredService<IDryRunPlanner>(),
            _storeCategoryCatalog,
            new RunProgressStore(),
            _timeProvider,
            NullLogger<RunExecutor>.Instance);

        return executor.ExecuteAsync(new QueuedRun(RunId, cardIds), CancellationToken.None);
    }

    private Task<ListingRun> LoadRunAsync() =>
        _db.ListingRuns.Include(run => run.Items).AsNoTracking().SingleAsync(run => run.Id == RunId);

    private sealed class FakeListingService : IListingService
    {
        public List<string> ListedSkus { get; } = [];

        public string? SignInError { get; set; }

        public Task<ListingRunResult> ListAsync(
            IReadOnlyList<CardListing> listings, IProgress<ListingProgress>? progress, CancellationToken cancellationToken)
        {
            if (SignInError is not null)
            {
                throw new EbayNotSignedInException(SignInError);
            }

            ListedSkus.AddRange(listings.Select(listing => listing.Sku));

            return Task.FromResult(new ListingRunResult(listings.Select(listing => new ListingOutcome
            {
                RowNumber = listing.RowNumber,
                Sku = listing.Sku,
                Title = listing.Title,
                Status = ListingStatus.Listed,
                ListingId = $"listing-{listing.RowNumber}"
            })));
        }
    }

    private sealed class FakeStoreCategoryCatalog : IStoreCategoryCatalog
    {
        public int RefreshCount { get; private set; }

        public string? SignInError { get; set; }

        public Task<IReadOnlyList<StoreCategory>> RefreshAsync(CancellationToken cancellationToken)
        {
            RefreshCount++;

            if (SignInError is not null)
            {
                throw new EbayNotSignedInException(SignInError);
            }

            return Task.FromResult<IReadOnlyList<StoreCategory>>([]);
        }
    }
}
