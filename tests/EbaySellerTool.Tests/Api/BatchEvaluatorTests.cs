using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Import;
using EbaySellerTool.Core.Validation;
using EbaySellerTool.Tests.TestSupport;
using Microsoft.Extensions.DependencyInjection;

namespace EbaySellerTool.Tests.Api;

public sealed class BatchEvaluatorTests : IDisposable
{
    private readonly TemporaryDirectory _directory = new();
    private readonly ServiceProvider _services = TestSettings.CreateCoreServices();
    private readonly BatchEvaluator _evaluator;
    private readonly string _imagePath;

    public BatchEvaluatorTests()
    {
        _evaluator = new BatchEvaluator(_services.GetRequiredService<ICardListingParser>(), _services.GetRequiredService<ICardListingValidator>());
        _imagePath = _directory.CreateFile("card.jpg");
    }

    [Fact]
    public void Evaluate_CompleteCard_IsReadyWithGeneratedPreview()
    {
        var card = CompleteCard(id: 1);

        var evaluation = _evaluator.Evaluate([card])[1];

        Assert.Equal(CardStatus.Ready, evaluation.Status);
        Assert.Empty(evaluation.Errors);
        Assert.Equal("OGN-006-COMMON-NM", evaluation.Listing!.Sku);
    }

    [Fact]
    public void Evaluate_MissingPrice_NeedsAttentionWithPriceError()
    {
        var card = CompleteCard(id: 1);
        card.Price = null;

        var evaluation = _evaluator.Evaluate([card])[1];

        Assert.Equal(CardStatus.NeedsAttention, evaluation.Status);
        Assert.Equal("Price", Assert.Single(evaluation.Errors).Column);
    }

    [Fact]
    public void Evaluate_ListedCardWithoutErrors_IsListed()
    {
        var card = CompleteCard(id: 1);
        card.ListingId = "398436829376";

        Assert.Equal(CardStatus.Listed, _evaluator.Evaluate([card])[1].Status);
    }

    [Fact]
    public void Evaluate_TwoCardsWithSameSku_FlagsBoth()
    {
        var evaluations = _evaluator.Evaluate([CompleteCard(id: 1), CompleteCard(id: 2)]);

        Assert.All(evaluations.Values, evaluation => Assert.Equal(CardStatus.NeedsAttention, evaluation.Status));
        Assert.All(evaluations.Values, evaluation => Assert.Equal("SKU", Assert.Single(evaluation.Errors).Column));
    }

    [Fact]
    public void ToListingRow_UsesCardIdAsRowNumberAndJoinsImagePaths()
    {
        var card = CompleteCard(id: 42);
        card.ImagePaths = $"{_imagePath}|{_imagePath}";

        var row = BatchCardRows.ToListingRow(card);

        Assert.Equal(42, row.RowNumber);
        Assert.Equal($"{_imagePath} | {_imagePath}", row.GetValue(Core.Excel.ListingColumns.Images));
        Assert.Equal("1.5", row.GetValue(Core.Excel.ListingColumns.Price));
    }

    public void Dispose()
    {
        _services.Dispose();
        _directory.Dispose();
    }

    private BatchCard CompleteCard(int id) => new()
    {
        Id = id,
        Position = id,
        Game = "Riftbound",
        CardName = "Flame Chompers",
        CardNumber = "OGN · 006/298",
        Rarity = "Common",
        CardCondition = "NM",
        Price = 1.5m,
        Quantity = 1,
        ImagePaths = _imagePath
    };
}
