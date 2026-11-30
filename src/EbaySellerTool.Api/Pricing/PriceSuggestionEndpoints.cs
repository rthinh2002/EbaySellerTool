using EbaySellerTool.Api.Batches;

namespace EbaySellerTool.Api.Pricing;

public static class PriceSuggestionEndpoints
{
    private const string MissingDetailsMessage = "Fill in the card's game, name and number to get a price suggestion.";

    public static IEndpointRouteBuilder MapPriceSuggestionEndpoints(this IEndpointRouteBuilder routes)
    {
        var suggestion = routes.MapGroup("/batches/{batchId:int}/cards/{cardId:int}/price-suggestion");

        // Searches eBay again even when a suggestion exists, so the UI can also use it to retry.
        suggestion.MapPost("/", async (int batchId, int cardId, PriceSuggestionService service, CancellationToken token) =>
        {
            var result = await service.SuggestAsync(batchId, cardId, token);

            return result switch
            {
                { IsCardFound: false } => Results.NotFound(),
                { Suggestion: { } dto } => Results.Ok(dto),
                _ => ApiResults.ConflictProblem(MissingDetailsMessage)
            };
        });

        suggestion.MapPost("/accept", async (int batchId, int cardId, BatchService service, CancellationToken token) =>
            ApiResults.OkOrNotFound(await service.AcceptPriceSuggestionAsync(batchId, cardId, token)));

        suggestion.MapPost("/reject", async (int batchId, int cardId, BatchService service, CancellationToken token) =>
            ApiResults.OkOrNotFound(await service.RejectPriceSuggestionAsync(batchId, cardId, token)));

        return routes;
    }
}
