using EbaySellerTool.Api.Data;

namespace EbaySellerTool.Api.Batches;

public static class BatchEndpoints
{
    public static IEndpointRouteBuilder MapBatchEndpoints(this IEndpointRouteBuilder routes)
    {
        var batches = routes.MapGroup("/batches");

        batches.MapGet("/", (BatchService service, CancellationToken token) => service.ListAsync(token));

        batches.MapGet("/{batchId:int}", async (int batchId, BatchService service, CancellationToken token) =>
            ToResult(await service.GetAsync(batchId, token)));

        batches.MapPost("/", async (CreateBatchRequest request, BatchService service, CancellationToken token) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["Give the batch a name."] });
            }

            var batch = await service.CreateAsync(request.Name, token);
            return Results.Created($"/api/batches/{batch.Id}", batch);
        });

        batches.MapPut("/{batchId:int}", async (int batchId, RenameBatchRequest request, BatchService service, CancellationToken token) =>
            string.IsNullOrWhiteSpace(request.Name)
                ? Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["Give the batch a name."] })
                : ToResult(await service.RenameAsync(batchId, request.Name, token)));

        batches.MapDelete("/{batchId:int}", async (int batchId, BatchService service, CancellationToken token) =>
            await service.DeleteAsync(batchId, token) ? Results.NoContent() : Results.NotFound());

        batches.MapPost("/{batchId:int}/cards", async (int batchId, BatchService service, CancellationToken token) =>
            ToResult(await service.AddCardAsync(batchId, token)));

        batches.MapPut("/{batchId:int}/cards/{cardId:int}", async (int batchId, int cardId, CardUpdateRequest request, BatchService service, CancellationToken token) =>
            ToResult(await service.UpdateCardAsync(batchId, cardId, request, token)));

        batches.MapPost("/{batchId:int}/cards/bulk-update", async (int batchId, BulkCardUpdateRequest request, BatchService service, CancellationToken token) =>
            ToResult(await service.BulkUpdateAsync(batchId, request, token)));

        batches.MapDelete("/{batchId:int}/cards/{cardId:int}", async (int batchId, int cardId, BatchService service, CancellationToken token) =>
            ToResult(await service.DeleteCardAsync(batchId, cardId, token)));

        routes.MapGet("/cards/{cardId:int}/images/{index:int}", async (int cardId, int index, SellerToolDbContext db, CancellationToken token) =>
        {
            var card = await db.BatchCards.FindAsync([cardId], token);
            var imagePaths = card?.GetImagePaths() ?? [];

            // Only files recorded on the card are served, never an arbitrary path from the request.
            return index >= 0 && index < imagePaths.Count && File.Exists(imagePaths[index])
                ? Results.File(imagePaths[index], ImageContentTypes.For(imagePaths[index]))
                : Results.NotFound();
        });

        return routes;
    }

    private static IResult ToResult(BatchDetailsDto? batch) => batch is null ? Results.NotFound() : Results.Ok(batch);
}
