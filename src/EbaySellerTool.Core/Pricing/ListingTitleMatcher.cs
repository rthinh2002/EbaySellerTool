using System.Text.RegularExpressions;
using EbaySellerTool.Core.Cards;

namespace EbaySellerTool.Core.Pricing;

/// <summary>
/// Decides whether a search result is really a single copy of the same card. eBay keyword search also returns
/// multi-card "choose your card" listings, playsets, alternate arts and other cards that mention the name.
/// </summary>
public static partial class ListingTitleMatcher
{
    // Listings of several copies, or of a different printing, would distort a single card's price.
    private static readonly HashSet<string> OtherProductWords = ["LOT", "LOTS", "BUNDLE", "PLAYSET", "ALT", "ALTERNATE"];

    /// <summary>
    /// True when the title contains every word of the card name and the card's own number as whole words, and nothing
    /// marking a lot, playset or alternate art. "RAD-090/167" is matched by its number "090", so "RAD 090/167",
    /// "090/167" and "RAD-090" all count, but "090a" doesn't.
    /// </summary>
    public static bool IsSameCard(string title, string cardName, string cardNumber)
    {
        var titleWords = Words(title).ToHashSet();
        var nameWords = Words(cardName).ToHashSet();

        return nameWords.Count > 0
            && nameWords.All(titleWords.Contains)
            && NumberWord(cardNumber) is { } number
            && titleWords.Contains(number)
            && !titleWords.Any(word => IsOtherProductWord(word) && !nameWords.Contains(word));
    }

    private static bool IsOtherProductWord(string word) => OtherProductWords.Contains(word) || Quantity().IsMatch(word);

    /// <summary>The distinguishing part of a card number: the last word of its normalised form ("RAD-090/167" → "090").</summary>
    private static string? NumberWord(string cardNumber) => Words(CardNumbers.Normalize(cardNumber)).LastOrDefault();

    // Apostrophes are dropped rather than split on, so "Agony's" and "Agonys" match each other.
    private static IEnumerable<string> Words(string text) =>
        WordSeparator().Split(text.Replace("'", string.Empty).Replace("’", string.Empty).ToUpperInvariant())
            .Where(word => word.Length > 0);

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex WordSeparator();

    // "3X" or "X3", as in "3x Jarvan IV".
    [GeneratedRegex(@"^(\d+X|X\d+)$")]
    private static partial Regex Quantity();
}
