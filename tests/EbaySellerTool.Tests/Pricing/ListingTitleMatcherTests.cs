using EbaySellerTool.Core.Pricing;

namespace EbaySellerTool.Tests.Pricing;

public class ListingTitleMatcherTests
{
    [Theory]
    [InlineData("Evelynn, Consuming RAD 090/167 Epic Foil Riftbound TCG NM")]
    [InlineData("EVELYNN, CONSUMING 090/167 EPIC RADIANCE RIFTBOUND FOIL NM")]
    [InlineData("Evelynn Consuming RAD-090 Epic Riftbound NM")]
    [InlineData("NM Evelynn, Consuming Foil [RAD - 090/167] Riftbound")]
    public void IsSameCard_NumberWrittenDifferently_Matches(string title) =>
        Assert.True(ListingTitleMatcher.IsSameCard(title, "Evelynn Consuming", "RAD-090/167"));

    [Theory]
    [InlineData("Evelynn Consuming RAD 090a/167 Alternate Art Radiance Riftbound")]
    [InlineData("Riftbound - [RAD-090a/167 Foil] Evelynn, Consuming")]
    [InlineData("3x Evelynn, Consuming RAD 090/167 Epic Foil Riftbound TCG Playset NM")]
    [InlineData("Evelynn Consuming 090/167 Alt Art")]
    [InlineData("Riftbound: League of Legends TCG - Radiance - Singles 090/167")]
    [InlineData("Evelynn, Consuming 091/167 Epic Radiance")]
    public void IsSameCard_OtherPrintingLotOrCard_DoesNotMatch(string title) =>
        Assert.False(ListingTitleMatcher.IsSameCard(title, "Evelynn Consuming", "RAD-090/167"));

    [Fact]
    public void IsSameCard_ApostropheAndWordOrder_Matches() =>
        Assert.True(ListingTitleMatcher.IsSameCard("Agonys Embrace, Evelynn 153/167 Radiance", "Evelynn Agony's Embrace", "RAD-153/167"));

    [Fact]
    public void IsSameCard_YuGiOhCode_MatchesWholeCode() =>
        Assert.True(ListingTitleMatcher.IsSameCard("Blue-Eyes White Dragon LOB-EN001 Ultra Rare", "Blue-Eyes White Dragon", "LOB-EN001"));

    [Fact]
    public void IsSameCard_NameContainsExcludedWord_StillMatches() =>
        Assert.True(ListingTitleMatcher.IsSameCard("Alternate Reality Gate 045/100", "Alternate Reality Gate", "045/100"));
}
