using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Settings;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Storage;
using EbaySellerTool.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace EbaySellerTool.Tests.Api;

public sealed class AppSettingsStoreTests : IDisposable
{
    private readonly SellerToolDbContext _db = new(new DbContextOptionsBuilder<SellerToolDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    private readonly CountingReloader _reloader = new();
    private readonly AppSettingsStore _store;

    public AppSettingsStoreTests()
    {
        _store = new AppSettingsStore(_db, _reloader, Options.Create(TestSettings.Ebay(EbayEnvironment.Sandbox)), new FakeTimeProvider());
    }

    [Fact]
    public async Task SaveAsync_PolicyId_StoredForCurrentEnvironmentAndReloads()
    {
        await SaveAsync(SettingKeys.PaymentPolicyId, " 6253896000 ");

        var setting = await _db.AppSettings.SingleAsync();
        Assert.Equal(("Sandbox", "ListingDefaults:PaymentPolicyId", "6253896000"), (setting.Scope, setting.Name, setting.Value));
        Assert.Equal(1, _reloader.ReloadCount);
    }

    [Fact]
    public async Task SaveAsync_Template_StoredAsShared()
    {
        await SaveAsync(SettingKeys.DescriptionTemplate, "<p>{{CardName}}</p>");

        Assert.Equal(SettingScopes.Shared, (await _db.AppSettings.SingleAsync()).Scope);
    }

    [Fact]
    public async Task SaveAsync_ApiKey_StoredEncrypted()
    {
        await SaveAsync(SettingKeys.CardReadingApiKey, "sk-test-key");

        var setting = await _db.AppSettings.SingleAsync();
        Assert.True(setting.IsProtected);
        Assert.DoesNotContain("sk-test-key", setting.Value);
        Assert.Equal("sk-test-key", ProtectedSecrets.Unprotect(setting.Value));
    }

    [Fact]
    public async Task SaveAsync_ExistingSetting_UpdatesInPlace()
    {
        await SaveAsync(SettingKeys.CategoryId, "183454");

        await SaveAsync(SettingKeys.CategoryId, "183050");

        Assert.Equal("183050", (await _db.AppSettings.SingleAsync()).Value);
    }

    [Fact]
    public async Task SaveAsync_BlankValue_RemovesSavedSetting()
    {
        await SaveAsync(SettingKeys.CardReadingApiKey, "sk-test-key");

        await SaveAsync(SettingKeys.CardReadingApiKey, " ");

        Assert.Empty(_db.AppSettings);
        Assert.False(await _store.IsSavedAsync(SettingKeys.CardReadingApiKey, CancellationToken.None));
    }

    public void Dispose() => _db.Dispose();

    private Task SaveAsync(SettingKey key, string? value) =>
        _store.SaveAsync(new Dictionary<SettingKey, string?> { [key] = value }, CancellationToken.None);

    private sealed class CountingReloader : ISettingsReloader
    {
        public int ReloadCount { get; private set; }

        public void Reload() => ReloadCount++;
    }
}
