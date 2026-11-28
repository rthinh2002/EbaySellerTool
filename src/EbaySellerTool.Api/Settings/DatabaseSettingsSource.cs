using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Settings;

/// <summary>Adds <see cref="DatabaseSettingsProvider"/> to configuration and lets the app reload it after saving a setting.</summary>
public sealed class DatabaseSettingsSource(string connectionString, EbayEnvironment environment) : IConfigurationSource, ISettingsReloader
{
    private DatabaseSettingsProvider? _provider;

    public IConfigurationProvider Build(IConfigurationBuilder builder)
    {
        _provider = new DatabaseSettingsProvider(connectionString, environment);
        return _provider;
    }

    public void Reload() =>
        (_provider ?? throw new InvalidOperationException("Database settings were reloaded before configuration was built.")).Reload();
}
