namespace EbaySellerTool.Api.Listings;

public static class ListingEndpoints
{
    public static IEndpointRouteBuilder MapListingEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/listings", (ListingQuery query, CancellationToken token) => query.ListAsync(token));
        return routes;
    }
}
