using System.Security.Cryptography;
using EbaySellerTool.Core.Configuration;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Core.Ebay.Auth;

public sealed class EbaySignInService(
    IEbayOAuthClient oauthClient, ITokenStore tokenStore, IOptions<EbayOptions> ebayOptions, TimeProvider timeProvider) : IEbaySignInService
{
    private const int StateByteCount = 16;

    private const string NoCodeMessage = "That address doesn't contain an eBay authorization code. Copy the whole address bar and try again.";
    private const string WrongAttemptMessage = "That address is from a different sign-in attempt. Use the eBay page opened by this sign-in.";

    private readonly EbayOptions _ebay = ebayOptions.Value;

    public IReadOnlyList<string> GetMissingAppSettings() => _ebay.ActiveCredentials.GetMissingSettings(_ebay.Environment);

    public SignInAttempt Start()
    {
        var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(StateByteCount));
        return new SignInAttempt(oauthClient.BuildConsentUrl(state), state, timeProvider.GetUtcNow());
    }

    public async Task<SignInResult> CompleteAsync(SignInAttempt attempt, string pastedAddress, CancellationToken cancellationToken)
    {
        if (!AuthorizationRedirect.TryParse(pastedAddress, out var redirect))
        {
            return SignInResult.WrongAddress(NoCodeMessage);
        }

        // eBay may drop the state on some accept pages, so only a different state is rejected.
        if (redirect!.State is not null && redirect.State != attempt.State)
        {
            return SignInResult.WrongAddress(WrongAttemptMessage);
        }

        try
        {
            var token = await oauthClient.ExchangeAuthorizationCodeAsync(redirect.Code, cancellationToken);
            await tokenStore.SaveAsync(_ebay.Environment, token, cancellationToken);
            return SignInResult.Success(token.RefreshTokenExpiresAt);
        }
        catch (EbayApiException exception)
        {
            return SignInResult.Rejected(
                $"eBay didn't accept the sign-in: {exception.Message} The code only lasts about 5 minutes; start the sign-in again if it expired.");
        }
    }
}
