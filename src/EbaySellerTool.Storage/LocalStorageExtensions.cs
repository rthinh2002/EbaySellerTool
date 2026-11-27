using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Core.Ebay.Media;
using EbaySellerTool.Core.Ebay.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EbaySellerTool.Storage;

/// <summary>Wires the per-user files in %LOCALAPPDATA%\EbaySellerTool into a host (CLI or API).</summary>
public static class LocalStorageExtensions
{
    public static IServiceCollection AddLocalStorage(this IServiceCollection services)
    {
        services.AddSingleton<ITokenStore, ProtectedFileTokenStore>();
        services.AddSingleton<IImageUrlCache, JsonFileImageUrlCache>();
        services.AddSingleton<IStoreCategoryCache, JsonFileStoreCategoryCache>();

        return services;
    }

    /// <summary>
    /// Layers the settings written by <c>ebaytool setup</c> for the configured eBay environment over the host's own settings.
    /// </summary>
    public static IConfigurationBuilder AddUserSettings(this IConfigurationManager configuration)
    {
        var environment = configuration.GetValue($"{EbayOptions.SectionName}:{nameof(EbayOptions.Environment)}", EbayEnvironment.Sandbox);
        return configuration.AddJsonFile(UserSettingsFile.PathFor(environment), optional: true);
    }
}
