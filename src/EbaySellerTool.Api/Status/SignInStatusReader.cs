using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay.Auth;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Status;

public sealed class SignInStatusReader(IOptions<EbayOptions> ebayOptions, ITokenStore tokenStore, TimeProvider timeProvider)
{
    /// <summary>Signed in while the refresh token is valid; the short-lived access token is renewed from it on demand.</summary>
    public async Task<SignInStatus> ReadAsync(CancellationToken cancellationToken)
    {
        var token = await tokenStore.LoadAsync(ebayOptions.Value.Environment, cancellationToken);
        var isSignedIn = token is not null && token.RefreshTokenExpiresAt > timeProvider.GetUtcNow();

        return new SignInStatus(isSignedIn, token?.RefreshTokenExpiresAt);
    }
}
