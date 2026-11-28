namespace EbaySellerTool.Core.Ebay.Auth;

/// <param name="State">Random value eBay echoes back, proving the pasted address belongs to this attempt.</param>
public sealed record SignInAttempt(Uri ConsentUrl, string State, DateTimeOffset StartedAt);
