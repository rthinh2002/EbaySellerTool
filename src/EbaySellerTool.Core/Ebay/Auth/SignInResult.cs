namespace EbaySellerTool.Core.Ebay.Auth;

public sealed record SignInResult
{
    private SignInResult(DateTimeOffset? expiresAt, string? error, bool canPasteAgain)
    {
        ExpiresAt = expiresAt;
        Error = error;
        CanPasteAgain = canPasteAgain;
    }

    /// <summary>When the sign-in runs out and has to be repeated (about 18 months).</summary>
    public DateTimeOffset? ExpiresAt { get; }

    public string? Error { get; }

    /// <summary>The pasted address was wrong, so pasting the right one can still finish this attempt.</summary>
    public bool CanPasteAgain { get; }

    public bool IsSuccess => Error is null;

    public static SignInResult Success(DateTimeOffset expiresAt) => new(expiresAt, null, canPasteAgain: false);

    public static SignInResult WrongAddress(string error) => new(null, error, canPasteAgain: true);

    public static SignInResult Rejected(string error) => new(null, error, canPasteAgain: false);
}
