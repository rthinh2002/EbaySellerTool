namespace EbaySellerTool.Core.Ebay.Auth;

/// <summary>A token for the app itself rather than a signed-in seller, used for public data such as search results.</summary>
public sealed record ApplicationToken(string AccessToken, DateTimeOffset ExpiresAt);
