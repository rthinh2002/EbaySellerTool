using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Settings;

public static class SettingScopes
{
    public const string Shared = "Shared";

    public static string For(SettingKey key, EbayEnvironment environment) => key.IsPerEnvironment ? environment.ToString() : Shared;
}
