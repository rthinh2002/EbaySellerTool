using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Tests.TestSupport;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace EbaySellerTool.Tests.Ebay.Auth;

public class EbaySignInServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);

    private readonly InMemoryTokenStore _tokenStore = new();
    private readonly FakeOAuthClient _oauthClient = new();
    private readonly EbaySignInService _service;
    private readonly SignInAttempt _attempt;

    public EbaySignInServiceTests()
    {
        _service = new EbaySignInService(_oauthClient, _tokenStore, Options.Create(TestSettings.Ebay()), new FakeTimeProvider(Now));
        _attempt = _service.Start();
    }

    [Fact]
    public void Start_BuildsConsentUrlWithRandomState()
    {
        var other = _service.Start();

        Assert.Equal($"https://auth.test/consent?state={_attempt.State}", _attempt.ConsentUrl.AbsoluteUri);
        Assert.NotEqual(_attempt.State, other.State);
        Assert.Equal(Now, _attempt.StartedAt);
    }

    [Fact]
    public async Task CompleteAsync_AddressWithCodeAndMatchingState_SavesTokenAndReturnsExpiry()
    {
        var result = await _service.CompleteAsync(_attempt, $"https://accept.test/?state={_attempt.State}&code=v%5E1.1", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(FakeOAuthClient.RefreshTokenExpiresAt, result.ExpiresAt);
        Assert.Equal("v^1.1", _oauthClient.ExchangedCode);
        Assert.NotNull(_tokenStore.Token);
    }

    [Fact]
    public async Task CompleteAsync_AddressWithoutCode_CanPasteAgain()
    {
        var result = await _service.CompleteAsync(_attempt, "https://accept.test/?state=x", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.True(result.CanPasteAgain);
        Assert.Null(_tokenStore.Token);
    }

    [Fact]
    public async Task CompleteAsync_StateFromAnotherAttempt_CanPasteAgain()
    {
        var result = await _service.CompleteAsync(_attempt, "https://accept.test/?state=OTHER&code=abc", CancellationToken.None);

        Assert.True(result.CanPasteAgain);
        Assert.Contains("different sign-in", result.Error);
        Assert.Null(_oauthClient.ExchangedCode);
    }

    [Fact]
    public async Task CompleteAsync_EbayRejectsCode_FailsWithoutRetry()
    {
        _oauthClient.ExchangeError = "invalid_grant";

        var result = await _service.CompleteAsync(_attempt, "https://accept.test/?code=abc", CancellationToken.None);

        Assert.False(result.CanPasteAgain);
        Assert.Contains("invalid_grant", result.Error);
        Assert.Null(_tokenStore.Token);
    }

    [Fact]
    public void GetMissingAppSettings_NoCredentials_ListsThem()
    {
        Assert.Equal(
            ["Ebay:Production:ClientId", "Ebay:Production:ClientSecret", "Ebay:Production:RuName"],
            _service.GetMissingAppSettings());
    }

    private sealed class FakeOAuthClient : IEbayOAuthClient
    {
        public static readonly DateTimeOffset RefreshTokenExpiresAt = Now.AddMonths(18);

        public string? ExchangedCode { get; private set; }

        public string? ExchangeError { get; set; }

        public Uri BuildConsentUrl(string state) => new($"https://auth.test/consent?state={state}");

        public Task<EbayToken> ExchangeAuthorizationCodeAsync(string authorizationCode, CancellationToken cancellationToken)
        {
            if (ExchangeError is not null)
            {
                throw new EbayApiException(ExchangeError);
            }

            ExchangedCode = authorizationCode;
            return Task.FromResult(new EbayToken("access", Now.AddHours(2), "refresh", RefreshTokenExpiresAt));
        }

        public Task<EbayToken> RefreshAsync(EbayToken token, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ApplicationToken> RequestApplicationTokenAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
