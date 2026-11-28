using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Settings;

/// <summary>Saves settings chosen in the app and reloads configuration, so the new values apply straight away.</summary>
public sealed class AppSettingsStore(
    SellerToolDbContext db, ISettingsReloader settingsReloader, IOptions<EbayOptions> ebayOptions, TimeProvider timeProvider)
{
    private readonly EbayEnvironment _environment = ebayOptions.Value.Environment;

    /// <param name="values">A null or blank value removes the saved setting, so the value from appsettings or setup applies again.</param>
    public async Task SaveAsync(IReadOnlyDictionary<SettingKey, string?> values, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        foreach (var (key, value) in values)
        {
            var scope = SettingScopes.For(key, _environment);
            var existing = await db.AppSettings.FindAsync([scope, key.Name], cancellationToken);

            if (string.IsNullOrWhiteSpace(value))
            {
                RemoveIfPresent(existing);
            }
            else
            {
                Upsert(existing, key, scope, value.Trim(), now);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        settingsReloader.Reload();
    }

    public Task<bool> IsSavedAsync(SettingKey key, CancellationToken cancellationToken)
    {
        var scope = SettingScopes.For(key, _environment);
        return db.AppSettings.AnyAsync(setting => setting.Scope == scope && setting.Name == key.Name, cancellationToken);
    }

    private void RemoveIfPresent(AppSetting? existing)
    {
        if (existing is not null)
        {
            db.AppSettings.Remove(existing);
        }
    }

    private void Upsert(AppSetting? existing, SettingKey key, string scope, string value, DateTimeOffset now)
    {
        var storedValue = key.IsSecret ? ProtectedSecrets.Protect(value) : value;

        if (existing is null)
        {
            db.AppSettings.Add(new AppSetting { Scope = scope, Name = key.Name, Value = storedValue, IsProtected = key.IsSecret, UpdatedAt = now });
            return;
        }

        existing.Value = storedValue;
        existing.IsProtected = key.IsSecret;
        existing.UpdatedAt = now;
    }
}
