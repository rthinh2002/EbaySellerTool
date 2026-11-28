using EbaySellerTool.Api.Status;
using EbaySellerTool.Core.Configuration;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Runs;

/// <summary>Checks what a live run needs before it is queued, so the owner hears about it straight away.</summary>
public sealed class LiveListingReadiness(
    IOptions<ListingDefaultsOptions> listingDefaults, IOptions<EbayOptions> ebayOptions, SignInStatusReader signInReader)
{
    public async Task<string?> FindProblemAsync(CancellationToken cancellationToken)
    {
        var missingSettings = listingDefaults.Value.GetMissingRequiredSettings();

        if (missingSettings.Count > 0)
        {
            return $"Listing isn't set up yet. Missing: {string.Join(", ", missingSettings)}. Run 'ebaytool setup' first.";
        }

        var signIn = await signInReader.ReadAsync(cancellationToken);

        return signIn.IsSignedIn
            ? null
            : $"Not signed in to eBay {ebayOptions.Value.Environment}. Run 'ebaytool auth' to sign in.";
    }
}
