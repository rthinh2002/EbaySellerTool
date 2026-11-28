using System.Net;
using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Configuration;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Core.Descriptions;

/// <summary>Fills an HTML template's <c>{{Placeholder}}</c> tokens (see <see cref="DescriptionTemplates.Placeholders"/>) with the card's details.</summary>
public sealed class ListingDescriptionBuilder(IOptionsMonitor<ListingDefaultsOptions> listingDefaults) : IListingDescriptionBuilder
{
    private const string HtmlLineBreak = "\n";

    private readonly Lock _templateLock = new();

    // The template only changes when the settings do, so it is read once per setting value rather than per card.
    private (string Text, string Path, string Template)? _cachedTemplate;

    public string Build(CardListing listing) => Build(listing, CurrentTemplate());

    public string Build(CardListing listing, string template)
    {
        var placeholders = new Dictionary<string, string>
        {
            ["Title"] = Encode(listing.Title),
            ["Game"] = Encode(listing.Game),
            ["CardName"] = Encode(listing.CardName),
            ["SetName"] = Encode(listing.SetName),
            ["CardNumber"] = Encode(listing.CardNumber),
            ["Rarity"] = Encode(listing.Rarity),
            ["Language"] = Encode(listing.Language),
            ["Condition"] = Encode(listing.Condition.ToDisplayName()),
            ["Details"] = BuildDetailsList(listing),
            ["Description"] = BuildCustomDescription(listing.Description)
        };

        return placeholders.Aggregate(
            template,
            (html, placeholder) => html.Replace($"{{{{{placeholder.Key}}}}}", placeholder.Value, StringComparison.OrdinalIgnoreCase));
    }

    private string CurrentTemplate()
    {
        var options = listingDefaults.CurrentValue;

        lock (_templateLock)
        {
            if (_cachedTemplate is not { } cached
                || cached.Text != options.DescriptionTemplate
                || cached.Path != options.DescriptionTemplatePath)
            {
                cached = (options.DescriptionTemplate, options.DescriptionTemplatePath, DescriptionTemplates.Resolve(options));
                _cachedTemplate = cached;
            }

            return cached.Template;
        }
    }

    private static string BuildDetailsList(CardListing listing)
    {
        (string Label, string? Value)[] details =
        [
            ("Game", listing.Game),
            ("Card Name", listing.CardName),
            ("Set", listing.SetName),
            ("Card Number", listing.CardNumber),
            ("Rarity", listing.Rarity),
            ("Language", listing.Language),
            ("Condition", listing.Condition.ToDisplayName())
        ];

        return string.Join(
            HtmlLineBreak,
            details
                .Where(detail => !string.IsNullOrWhiteSpace(detail.Value))
                .Select(detail => $"<li><strong>{Encode(detail.Label)}:</strong> {Encode(detail.Value)}</li>"));
    }

    private static string BuildCustomDescription(string? description) =>
        string.IsNullOrWhiteSpace(description)
            ? string.Empty
            : $"<p>{Encode(description).ReplaceLineEndings("<br>")}</p>";

    private static string Encode(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);
}
