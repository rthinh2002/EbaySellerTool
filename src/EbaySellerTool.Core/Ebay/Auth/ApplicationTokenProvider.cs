namespace EbaySellerTool.Core.Ebay.Auth;

/// <summary>
/// Supplies an application token for eBay's public APIs (such as Browse search), fetching a new one shortly before
/// the current one expires. Nothing is stored: a token lasts about two hours and costs one call to replace.
/// </summary>
public sealed class ApplicationTokenProvider(IEbayOAuthClient oauthClient, TimeProvider timeProvider) : IAccessTokenProvider
{
    private static readonly TimeSpan RenewMargin = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _renewLock = new(1, 1);
    private ApplicationToken? _token;

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await _renewLock.WaitAsync(cancellationToken);

        try
        {
            if (_token is null || _token.ExpiresAt - RenewMargin <= timeProvider.GetUtcNow())
            {
                _token = await oauthClient.RequestApplicationTokenAsync(cancellationToken);
            }

            return _token.AccessToken;
        }
        finally
        {
            _renewLock.Release();
        }
    }
}
