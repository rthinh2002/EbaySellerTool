namespace EbaySellerTool.Api.Settings;

public sealed record DescriptionTemplateDto(string Html, DescriptionTemplateSource Source, IReadOnlyList<string> Placeholders);
