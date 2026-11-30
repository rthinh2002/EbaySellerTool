using EbaySellerTool.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EbaySellerTool.Api.Batches;

public sealed class BatchService(SellerToolDbContext db, BatchEvaluator evaluator, BatchMapper mapper, TimeProvider timeProvider)
{
    private const int DefaultQuantity = 1;

    public async Task<IReadOnlyList<BatchSummaryDto>> ListAsync(CancellationToken cancellationToken)
    {
        var batches = await db.Batches.Include(batch => batch.Cards).AsNoTracking()
            .OrderByDescending(batch => batch.UpdatedAt)
            .ToListAsync(cancellationToken);

        return [.. batches.Select(batch => BatchMapper.ToSummary(batch, evaluator.Evaluate(batch.Cards)))];
    }

    public async Task<BatchDetailsDto?> GetAsync(int batchId, CancellationToken cancellationToken)
    {
        var batch = await LoadAsync(batchId, cancellationToken);
        return batch is null ? null : ToDetails(batch);
    }

    public async Task<BatchDetailsDto> CreateAsync(string name, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var batch = new Batch { Name = name.Trim(), CreatedAt = now, UpdatedAt = now };

        db.Batches.Add(batch);
        await db.SaveChangesAsync(cancellationToken);

        return ToDetails(batch);
    }

    public async Task<BatchDetailsDto?> RenameAsync(int batchId, string name, CancellationToken cancellationToken)
    {
        var batch = await LoadAsync(batchId, cancellationToken);

        if (batch is null)
        {
            return null;
        }

        batch.Name = name.Trim();
        return await SaveAsync(batch, cancellationToken);
    }

    public async Task<bool> DeleteAsync(int batchId, CancellationToken cancellationToken)
    {
        var deleted = await db.Batches.Where(batch => batch.Id == batchId).ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    public async Task<BatchDetailsDto?> AddCardAsync(int batchId, CancellationToken cancellationToken)
    {
        var batch = await LoadAsync(batchId, cancellationToken);

        if (batch is null)
        {
            return null;
        }

        batch.Cards.Add(new BatchCard { Position = NextPosition(batch), Quantity = DefaultQuantity, UpdatedAt = timeProvider.GetUtcNow() });

        return await SaveAsync(batch, cancellationToken);
    }

    public async Task<BatchDetailsDto?> UpdateCardAsync(int batchId, int cardId, CardUpdateRequest request, CancellationToken cancellationToken)
    {
        if (await LoadCardAsync(batchId, cardId, cancellationToken) is not (var batch, var card))
        {
            return null;
        }

        ApplyUpdate(card, request);
        card.UpdatedAt = timeProvider.GetUtcNow();

        return await SaveAsync(batch, cancellationToken);
    }

    public async Task<BatchDetailsDto?> BulkUpdateAsync(int batchId, BulkCardUpdateRequest request, CancellationToken cancellationToken)
    {
        var batch = await LoadAsync(batchId, cancellationToken);

        if (batch is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();

        foreach (var card in batch.Cards.Where(card => request.CardIds.Contains(card.Id)))
        {
            ApplyBulkUpdate(card, request);
            card.UpdatedAt = now;
        }

        return await SaveAsync(batch, cancellationToken);
    }

    public async Task<BatchDetailsDto?> DeleteCardAsync(int batchId, int cardId, CancellationToken cancellationToken)
    {
        if (await LoadCardAsync(batchId, cardId, cancellationToken) is not (var batch, var card))
        {
            return null;
        }

        batch.Cards.Remove(card);
        return await SaveAsync(batch, cancellationToken);
    }

    /// <summary>Appends new cards (for example from a scan) after the batch's existing cards.</summary>
    public async Task<BatchDetailsDto?> AddCardsAsync(int batchId, IReadOnlyList<BatchCard> newCards, CancellationToken cancellationToken)
    {
        var batch = await LoadAsync(batchId, cancellationToken);

        if (batch is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var nextPosition = NextPosition(batch);

        foreach (var card in newCards)
        {
            card.Position = nextPosition++;
            card.UpdatedAt = now;
            batch.Cards.Add(card);
        }

        return await SaveAsync(batch, cancellationToken);
    }

    public async Task<BatchDetailsDto?> AttachImageAsync(int batchId, int cardId, string imagePath, CancellationToken cancellationToken)
    {
        if (await LoadCardAsync(batchId, cardId, cancellationToken) is not (var batch, var card))
        {
            return null;
        }

        card.AddImagePath(imagePath);
        card.UpdatedAt = timeProvider.GetUtcNow();

        return await SaveAsync(batch, cancellationToken);
    }

    /// <summary>Sets the card's price to its waiting suggestion. Without one (already decided, or out of date) nothing changes.</summary>
    public Task<BatchDetailsDto?> AcceptPriceSuggestionAsync(int batchId, int cardId, CancellationToken cancellationToken) =>
        DecidePriceSuggestionAsync(batchId, cardId, (card, now) => card.AcceptPriceSuggestion(now), cancellationToken);

    /// <summary>Turns the waiting suggestion down and clears the card's price.</summary>
    public Task<BatchDetailsDto?> RejectPriceSuggestionAsync(int batchId, int cardId, CancellationToken cancellationToken) =>
        DecidePriceSuggestionAsync(batchId, cardId, (card, now) => card.RejectPriceSuggestion(now), cancellationToken);

    private async Task<BatchDetailsDto?> DecidePriceSuggestionAsync(
        int batchId, int cardId, Func<BatchCard, DateTimeOffset, bool> decide, CancellationToken cancellationToken)
    {
        if (await LoadCardAsync(batchId, cardId, cancellationToken) is not (var batch, var card))
        {
            return null;
        }

        return decide(card, timeProvider.GetUtcNow()) ? await SaveAsync(batch, cancellationToken) : ToDetails(batch);
    }

    private Task<Batch?> LoadAsync(int batchId, CancellationToken cancellationToken) =>
        db.Batches
            .Include(batch => batch.Cards)
            .ThenInclude(card => card.PriceSuggestion)
            .FirstOrDefaultAsync(batch => batch.Id == batchId, cancellationToken);

    /// <returns>The batch and its card, or null when either doesn't exist.</returns>
    private async Task<(Batch Batch, BatchCard Card)?> LoadCardAsync(int batchId, int cardId, CancellationToken cancellationToken)
    {
        var batch = await LoadAsync(batchId, cancellationToken);
        var card = batch?.Cards.FirstOrDefault(candidate => candidate.Id == cardId);

        return batch is null || card is null ? null : (batch, card);
    }

    private static int NextPosition(Batch batch) => batch.Cards.Count == 0 ? 1 : batch.Cards.Max(card => card.Position) + 1;

    private async Task<BatchDetailsDto> SaveAsync(Batch batch, CancellationToken cancellationToken)
    {
        batch.UpdatedAt = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);

        return ToDetails(batch);
    }

    private BatchDetailsDto ToDetails(Batch batch) => mapper.ToDetails(batch, evaluator.Evaluate(batch.Cards));

    private static void ApplyUpdate(BatchCard card, CardUpdateRequest request)
    {
        card.Sku = Clean(request.Sku);
        card.Title = Clean(request.Title);
        card.Game = Clean(request.Game);
        card.CardName = Clean(request.CardName);
        card.SetName = Clean(request.SetName);
        card.CardNumber = Clean(request.CardNumber);
        card.Rarity = Clean(request.Rarity);
        card.Language = Clean(request.Language);
        card.CardCondition = Clean(request.CardCondition);
        card.Price = request.Price;
        card.Quantity = request.Quantity;
        card.StoreCategory = Clean(request.StoreCategory);
        card.CategoryId = Clean(request.CategoryId);
        card.Description = Clean(request.Description);
    }

    private static void ApplyBulkUpdate(BatchCard card, BulkCardUpdateRequest request)
    {
        card.Game = Clean(request.Game) ?? card.Game;
        card.CardCondition = Clean(request.CardCondition) ?? card.CardCondition;
        card.Price = request.Price ?? card.Price;
        card.Quantity = request.Quantity ?? card.Quantity;
        card.StoreCategory = Clean(request.StoreCategory) ?? card.StoreCategory;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
