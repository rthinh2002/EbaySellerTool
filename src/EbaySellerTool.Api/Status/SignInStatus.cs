namespace EbaySellerTool.Api.Status;

public sealed record SignInStatus(bool IsSignedIn, DateTimeOffset? ExpiresAt);
