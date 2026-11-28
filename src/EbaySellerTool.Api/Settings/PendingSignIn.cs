using EbaySellerTool.Core.Ebay.Auth;

namespace EbaySellerTool.Api.Settings;

/// <summary>The sign-in the seller has started in the app and not finished yet. One at a time: this is a single-user app.</summary>
public sealed class PendingSignIn(TimeProvider timeProvider)
{
    // eBay's authorization code itself lasts about 5 minutes; this leaves time to sign in and copy the address.
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    private readonly Lock _lock = new();
    private SignInAttempt? _attempt;

    public void Set(SignInAttempt attempt)
    {
        lock (_lock)
        {
            _attempt = attempt;
        }
    }

    /// <returns>The attempt, or null when none was started or it is too old.</returns>
    public SignInAttempt? Find()
    {
        lock (_lock)
        {
            return _attempt is not null && timeProvider.GetUtcNow() - _attempt.StartedAt < Lifetime ? _attempt : null;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _attempt = null;
        }
    }
}
