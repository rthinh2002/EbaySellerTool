namespace EbaySellerTool.Api.Settings;

/// <param name="KeySource">Where the Anthropic API key comes from; the key itself is never sent to the browser.</param>
public sealed record CardReadingSettingsDto(bool IsConfigured, ApiKeySource KeySource, string Model);
