using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Descriptions;
using EbaySellerTool.Tests.TestSupport;

namespace EbaySellerTool.Tests.Descriptions;

public class ListingDescriptionBuilderTests
{
    [Fact]
    public void Build_DefaultTemplate_ListsOnlyFilledInDetails()
    {
        var listing = TestListings.Valid() with { Rarity = null };

        var html = CreateBuilder().Build(listing);

        Assert.Contains("<li><strong>Card Number:</strong> LOB-EN001</li>", html);
        Assert.Contains("<li><strong>Condition:</strong> Near Mint or Better</li>", html);
        Assert.DoesNotContain("Rarity", html);
        Assert.DoesNotContain("{{", html);
    }

    [Fact]
    public void Build_DefaultTemplate_IncludesStorePolicyTextWithCardCondition()
    {
        var listing = TestListings.Valid() with { Condition = Core.Cards.CardCondition.LightlyPlayed };

        var html = CreateBuilder().Build(listing);

        Assert.Contains("This card is in Lightly Played (Excellent) condition, sleeved straight out of the pack.", html);
        Assert.Contains("Cards will be sleeved and sent in a top loader.", html);
        Assert.Contains("All purchases are final.", html);
    }

    [Fact]
    public void Build_HtmlEncodesValuesAndKeepsLineBreaks()
    {
        var listing = TestListings.Valid() with { CardName = "Ash & <Pikachu>", Description = "Line one\nLine two" };

        var html = CreateBuilder().Build(listing);

        Assert.Contains("Ash &amp; &lt;Pikachu&gt;", html);
        Assert.Contains("<p>Line one<br>Line two</p>", html);
    }

    [Fact]
    public void Build_CustomTemplate_ReplacesPlaceholders()
    {
        using var directory = new TemporaryDirectory();
        var templatePath = directory.GetFilePath("template.html");
        File.WriteAllText(templatePath, "<h1>{{CardName}}</h1><span>{{condition}}</span>");

        var html = CreateBuilder(templatePath).Build(TestListings.Valid());

        Assert.Equal("<h1>Blue-Eyes White Dragon</h1><span>Near Mint or Better</span>", html);
    }

    [Fact]
    public void Build_TemplateTextSet_TakesPrecedenceOverFile()
    {
        var options = TestSettings.ListingDefaults("missing-file.html");
        options.DescriptionTemplate = "<b>{{CardName}}</b>";

        var html = new ListingDescriptionBuilder(new TestOptionsMonitor<ListingDefaultsOptions>(options)).Build(TestListings.Valid());

        Assert.Equal("<b>Blue-Eyes White Dragon</b>", html);
    }

    [Fact]
    public void Build_TemplateChangedWhileRunning_UsesNewTemplate()
    {
        var monitor = new TestOptionsMonitor<ListingDefaultsOptions>(TestSettings.ListingDefaults());
        var builder = new ListingDescriptionBuilder(monitor);
        builder.Build(TestListings.Valid());

        monitor.CurrentValue = TestSettings.ListingDefaults();
        monitor.CurrentValue.DescriptionTemplate = "<i>{{Rarity}}</i>";

        Assert.Equal("<i>Ultra Rare</i>", builder.Build(TestListings.Valid()));
    }

    [Fact]
    public void Build_WithGivenTemplate_IgnoresConfiguredTemplate()
    {
        var html = CreateBuilder().Build(TestListings.Valid(), "{{CardNumber}}");

        Assert.Equal("LOB-EN001", html);
    }

    [Fact]
    public void Build_EveryListedPlaceholder_IsReplaced()
    {
        var template = string.Concat(DescriptionTemplates.Placeholders.Select(name => $"{{{{{name}}}}}"));

        var html = CreateBuilder().Build(DescriptionTemplates.SampleListing, template);

        Assert.DoesNotContain("{{", html);
        Assert.Contains("Flame Chompers", html);
    }

    private static ListingDescriptionBuilder CreateBuilder(string templatePath = "") =>
        new(new TestOptionsMonitor<ListingDefaultsOptions>(TestSettings.ListingDefaults(templatePath)));
}
