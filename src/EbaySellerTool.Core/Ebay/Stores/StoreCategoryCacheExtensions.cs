namespace EbaySellerTool.Core.Ebay.Stores;

public static class StoreCategoryCacheExtensions
{
    /// <returns>The saved store category paths, e.g. "/Riftbound"; empty when they have never been fetched.</returns>
    public static IReadOnlyList<string> LoadPaths(this IStoreCategoryCache cache) =>
        [.. (cache.Load() ?? []).Select(category => category.Path)];
}
