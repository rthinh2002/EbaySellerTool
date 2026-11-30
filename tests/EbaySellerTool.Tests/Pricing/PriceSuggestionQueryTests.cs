using EbaySellerTool.Core.Pricing;

namespace EbaySellerTool.Tests.Pricing;

public class PriceSuggestionQueryTests
{
    [Fact]
    public void Build_AllParts_JoinsThemWithSingleSpaces() =>
        Assert.Equal("Riftbound Pyke RAD-091/100", PriceSuggestionQuery.Build(" Riftbound ", "Pyke", "RAD-091/100"));

    [Fact]
    public void Build_InnerWhitespace_IsCollapsed() =>
        Assert.Equal("Riftbound Jarvan IV RAD-155", PriceSuggestionQuery.Build("Riftbound", "Jarvan   IV", "RAD-155"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Build_MissingPart_ReturnsNull(string? cardNumber) =>
        Assert.Null(PriceSuggestionQuery.Build("Riftbound", "Pyke", cardNumber));

    [Fact]
    public void Build_LongerThanEbayAllows_IsCutTo100Characters() =>
        Assert.Equal(100, PriceSuggestionQuery.Build("Riftbound", new string('a', 120), "RAD-1")!.Length);
}
