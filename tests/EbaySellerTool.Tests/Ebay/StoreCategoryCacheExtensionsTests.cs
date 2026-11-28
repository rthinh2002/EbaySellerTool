using EbaySellerTool.Core.Ebay.Stores;
using EbaySellerTool.Tests.TestSupport;

namespace EbaySellerTool.Tests.Ebay;

public class StoreCategoryCacheExtensionsTests
{
    [Fact]
    public void LoadPaths_SavedCategories_ReturnsPathsInOrder()
    {
        var cache = InMemoryStoreCategoryCache.WithPaths("/Riftbound", "/YU-GI-OH! Singles");

        Assert.Equal(["/Riftbound", "/YU-GI-OH! Singles"], cache.LoadPaths());
    }

    [Fact]
    public void LoadPaths_NeverFetched_ReturnsEmpty()
    {
        Assert.Empty(new InMemoryStoreCategoryCache().LoadPaths());
    }
}
