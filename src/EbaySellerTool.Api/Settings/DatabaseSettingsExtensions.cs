using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Settings;

public static class DatabaseSettingsExtensions
{
    public const string ConnectionStringName = "EbaySellerTool";

    /// <summary>
    /// Layers the settings saved in the app over everything added so far, and registers the source so saving can reload it.
    /// </summary>
    public static WebApplicationBuilder AddDatabaseSettings(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is missing.");
        var environment = builder.Configuration.GetValue($"{EbayOptions.SectionName}:{nameof(EbayOptions.Environment)}", EbayEnvironment.Sandbox);

        var source = new DatabaseSettingsSource(connectionString, environment);
        ((IConfigurationBuilder)builder.Configuration).Add(source);
        builder.Services.AddSingleton<ISettingsReloader>(source);

        return builder;
    }
}
