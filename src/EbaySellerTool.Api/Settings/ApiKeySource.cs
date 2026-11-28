namespace EbaySellerTool.Api.Settings;

public enum ApiKeySource
{
    None,

    /// <summary>Saved in the app (encrypted in the database).</summary>
    App,

    /// <summary>From user-secrets or appsettings, as set up for the CLI.</summary>
    UserSecrets,

    /// <summary>From the ANTHROPIC_API_KEY environment variable.</summary>
    EnvironmentVariable
}
