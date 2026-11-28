using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Settings;

/// <param name="StoreCategories">The saved store category paths, as offered in the batch editor.</param>
public sealed record SettingsDto(
    EbayEnvironment Environment,
    string MarketplaceId,
    EbaySignInDto Ebay,
    ListingSettingsDto Listing,
    DescriptionTemplateDto DescriptionTemplate,
    CardReadingSettingsDto CardReading,
    IReadOnlyList<string> StoreCategories);
