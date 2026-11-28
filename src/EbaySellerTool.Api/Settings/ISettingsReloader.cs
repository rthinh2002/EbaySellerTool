namespace EbaySellerTool.Api.Settings;

public interface ISettingsReloader
{
    /// <summary>Reads the saved settings again so options pick up the change.</summary>
    void Reload();
}
