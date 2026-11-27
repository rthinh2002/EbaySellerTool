using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Status;

/// <param name="MissingSettings">Listing settings still to choose in setup; empty when listing is ready.</param>
public sealed record StatusDto(
    EbayEnvironment Environment,
    string MarketplaceId,
    string Currency,
    bool IsSignedIn,
    DateTimeOffset? SignInExpiresAt,
    IReadOnlyList<string> MissingSettings,
    ListingDefaultsDto ListingDefaults,
    bool IsCardReadingConfigured,
    string CardReadingModel,
    int StoreCategoryCount);
