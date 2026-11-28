using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Storage;
using Microsoft.Data.SqlClient;

namespace EbaySellerTool.Api.Settings;

/// <summary>Reads the settings saved in the app (dbo.AppSettings) into configuration, environment-specific rows last.</summary>
public sealed class DatabaseSettingsProvider(string connectionString, EbayEnvironment environment) : ConfigurationProvider
{
    private const int InvalidObjectNameError = 208;

    private const string Query = """
        SELECT Name, Value, IsProtected
        FROM dbo.AppSettings
        WHERE Scope IN (@shared, @environment)
        ORDER BY CASE WHEN Scope = @shared THEN 0 ELSE 1 END
        """;

    public override void Load()
    {
        try
        {
            Data = ReadSettings();
        }
        catch (SqlException exception) when (exception.Number == InvalidObjectNameError)
        {
            throw new InvalidOperationException(
                "The database has no AppSettings table yet. Run the EbaySellerTool.Migrations project, then start the API again.", exception);
        }
    }

    /// <summary>Reads the settings again and tells options listeners, so saved changes apply without a restart.</summary>
    public void Reload()
    {
        Load();
        OnReload();
    }

    private Dictionary<string, string?> ReadSettings()
    {
        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        using var command = new SqlCommand(Query, connection);
        command.Parameters.AddWithValue("@shared", SettingScopes.Shared);
        command.Parameters.AddWithValue("@environment", environment.ToString());

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var value = reader.GetString(1);
            settings[reader.GetString(0)] = reader.GetBoolean(2) ? ProtectedSecrets.Unprotect(value) : value;
        }

        return settings;
    }
}
