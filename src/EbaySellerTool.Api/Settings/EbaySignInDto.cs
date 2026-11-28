namespace EbaySellerTool.Api.Settings;

/// <param name="MissingAppSettings">eBay app keys still to add to user-secrets; sign-in can't start until this is empty.</param>
public sealed record EbaySignInDto(IReadOnlyList<string> MissingAppSettings, bool IsSignedIn, DateTimeOffset? ExpiresAt);
