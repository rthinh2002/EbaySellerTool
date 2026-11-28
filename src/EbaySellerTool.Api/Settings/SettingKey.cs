namespace EbaySellerTool.Api.Settings;

/// <param name="Name">The configuration key the value overrides, e.g. "ListingDefaults:PaymentPolicyId".</param>
/// <param name="IsPerEnvironment">Kept separately for Sandbox and Production, like policy IDs.</param>
/// <param name="IsSecret">Encrypted in the database and never sent back to the browser.</param>
public sealed record SettingKey(string Name, bool IsPerEnvironment, bool IsSecret = false);
