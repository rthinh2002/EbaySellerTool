using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Workspace;
using EbaySellerTool.Core.Cards;

namespace EbaySellerTool.Api.Batches;

/// <summary>Batch endpoints that bring card images in: photo upload for a card, and adding cards cut from scans.</summary>
public static class BatchImageEndpoints
{
    public static IEndpointRouteBuilder MapBatchImageEndpoints(this IEndpointRouteBuilder routes)
    {
        var batches = routes.MapGroup("/batches/{batchId:int}");

        // A local single-user app called by its own UI: uploads skip antiforgery tokens.
        batches.MapPost("/cards/{cardId:int}/images", UploadCardImageAsync).DisableAntiforgery();
        batches.MapPost("/cards/from-scan", AddScannedCardsAsync);

        return routes;
    }

    private static async Task<IResult> UploadCardImageAsync(
        int batchId, int cardId, IFormFile file, BatchService service, WorkspaceFiles workspace, CancellationToken token)
    {
        if (!ListingLimits.SupportedImageExtensions.Contains(Path.GetExtension(file.FileName)))
        {
            return Problem("file", "Choose a JPG, PNG, GIF, BMP, TIFF, WEBP, HEIC or AVIF image.");
        }

        var imagePath = await workspace.SaveImageAsync(file, token);
        var batch = await service.AttachImageAsync(batchId, cardId, imagePath, token);

        return batch is null ? Results.NotFound() : Results.Ok(batch);
    }

    private static async Task<IResult> AddScannedCardsAsync(
        int batchId, AddScannedCardsRequest request, BatchService service, WorkspaceFiles workspace, CancellationToken token)
    {
        var cards = new List<BatchCard>();

        foreach (var scanned in request.Cards)
        {
            if (workspace.FindImage(scanned.ImageFile) is not { } imagePath)
            {
                return Problem("cards", $"Card image '{scanned.ImageFile}' wasn't found. Scan the cards again.");
            }

            cards.Add(new BatchCard
            {
                Game = scanned.Game,
                CardName = scanned.CardName,
                SetName = scanned.SetName,
                CardNumber = scanned.CardNumber,
                Rarity = scanned.Rarity,
                Language = scanned.Language,
                ImagePaths = imagePath
            });
        }

        var batch = await service.AddCardsAsync(batchId, cards, token);
        return batch is null ? Results.NotFound() : Results.Ok(batch);
    }

    private static IResult Problem(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
