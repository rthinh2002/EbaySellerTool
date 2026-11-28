namespace EbaySellerTool.Core.Ebay.Auth;

/// <summary>
/// Signs the seller in to eBay: they open the consent page, click Agree, and paste back the address eBay sends them to.
/// </summary>
public interface IEbaySignInService
{
    /// <summary>App settings (user-secrets) still needed before anyone can sign in; empty when ready.</summary>
    IReadOnlyList<string> GetMissingAppSettings();

    SignInAttempt Start();

    /// <param name="pastedAddress">The full address of the page eBay showed after the seller clicked Agree.</param>
    Task<SignInResult> CompleteAsync(SignInAttempt attempt, string pastedAddress, CancellationToken cancellationToken);
}
