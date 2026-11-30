using System.Text.RegularExpressions;

namespace EbaySellerTool.Core.Pricing;

/// <summary>The eBay search for a card's price: game, card name and card number, e.g. "Riftbound Pyke RAD-091/100".</summary>
public static partial class PriceSuggestionQuery
{
    // eBay truncates longer queries anyway; cutting here keeps the stored query equal to what was searched.
    private const int MaxLength = 100;

    /// <returns>The query, or null until every part is filled in.</returns>
    public static string? Build(params string?[] parts)
    {
        if (parts.Length == 0 || parts.Any(string.IsNullOrWhiteSpace))
        {
            return null;
        }

        var query = Whitespace().Replace(string.Join(' ', parts.Select(part => part!.Trim())), " ");
        return query.Length <= MaxLength ? query : query[..MaxLength].TrimEnd();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
