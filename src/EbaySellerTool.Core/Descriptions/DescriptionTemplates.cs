using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Core.Descriptions;

public static class DescriptionTemplates
{
    private const string DefaultTemplateResourceName = "EbaySellerTool.Core.Descriptions.DefaultDescriptionTemplate.html";

    private static readonly Lazy<string> DefaultTemplate = new(ReadDefaultTemplate);

    /// <summary>The <c>{{Name}}</c> placeholders a template can use.</summary>
    public static IReadOnlyList<string> Placeholders { get; } =
        ["Title", "Game", "CardName", "SetName", "CardNumber", "Rarity", "Language", "Condition", "Details", "Description"];

    /// <summary>A typical card for previewing a template before any real card is ready.</summary>
    public static CardListing SampleListing { get; } = new()
    {
        RowNumber = 1,
        Sku = "OGN-006-COMMON-NM",
        Title = "Flame Chompers OGN-006 Common Origins Riftbound NM",
        Game = "Riftbound",
        CardName = "Flame Chompers",
        SetName = "Origins",
        CardNumber = "OGN-006",
        Rarity = "Common",
        Language = "English",
        Condition = CardCondition.NearMintOrBetter,
        Quantity = 1,
        Price = 1.50m,
        ImagePaths = []
    };

    /// <summary>The built-in template, used when no other template is configured.</summary>
    public static string Default => DefaultTemplate.Value;

    /// <summary>The template in effect: the template text, else the template file, else the built-in template.</summary>
    public static string Resolve(ListingDefaultsOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.DescriptionTemplate))
        {
            return options.DescriptionTemplate;
        }

        return string.IsNullOrWhiteSpace(options.DescriptionTemplatePath)
            ? Default
            : File.ReadAllText(Path.GetFullPath(options.DescriptionTemplatePath));
    }

    private static string ReadDefaultTemplate()
    {
        using var stream = typeof(DescriptionTemplates).Assembly.GetManifestResourceStream(DefaultTemplateResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{DefaultTemplateResourceName}' is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
