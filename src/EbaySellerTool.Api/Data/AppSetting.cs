namespace EbaySellerTool.Api.Data;

/// <summary>One setting chosen in the app, stored under its configuration key (see Settings/SettingKeys).</summary>
public sealed class AppSetting
{
    public required string Scope { get; set; }
    public required string Name { get; set; }

    /// <summary>The value, DPAPI-encrypted and base64-encoded when <see cref="IsProtected"/> is set.</summary>
    public required string Value { get; set; }

    public bool IsProtected { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
