using EbaySellerTool.Core.Ebay.Auth;
using Microsoft.Extensions.Time.Testing;

namespace EbaySellerTool.Tests.Ebay.Auth;

public class ApplicationTokenProviderTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero));
    private readonly CountingOAuthClient _oauthClient;
    private readonly ApplicationTokenProvider _provider;

    public ApplicationTokenProviderTests()
    {
        _oauthClient = new CountingOAuthClient(_timeProvider);
        _provider = new ApplicationTokenProvider(_oauthClient, _timeProvider);
    }

    [Fact]
    public async Task GetAccessTokenAsync_ValidToken_ReusesIt()
    {
        await _provider.GetAccessTokenAsync(CancellationToken.None);
        _timeProvider.Advance(TimeSpan.FromMinutes(90));

        Assert.Equal("app-1", await _provider.GetAccessTokenAsync(CancellationToken.None));
        Assert.Equal(1, _oauthClient.RequestCount);
    }

    [Fact]
    public async Task GetAccessTokenAsync_TokenAboutToExpire_RequestsANewOne()
    {
        await _provider.GetAccessTokenAsync(CancellationToken.None);
        _timeProvider.Advance(TimeSpan.FromMinutes(116));

        Assert.Equal("app-2", await _provider.GetAccessTokenAsync(CancellationToken.None));
    }

    private sealed class CountingOAuthClient(TimeProvider timeProvider) : IEbayOAuthClient
    {
        public int RequestCount { get; private set; }

        public Task<ApplicationToken> RequestApplicationTokenAsync(CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(new ApplicationToken($"app-{RequestCount}", timeProvider.GetUtcNow().AddHours(2)));
        }

        public Uri BuildConsentUrl(string state) => throw new NotSupportedException();

        public Task<EbayToken> ExchangeAuthorizationCodeAsync(string authorizationCode, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<EbayToken> RefreshAsync(EbayToken token, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
