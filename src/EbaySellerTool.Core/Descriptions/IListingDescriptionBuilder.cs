using EbaySellerTool.Core.Cards;

namespace EbaySellerTool.Core.Descriptions;

public interface IListingDescriptionBuilder
{
    /// <summary>Fills the configured template with the card's details.</summary>
    string Build(CardListing listing);

    /// <summary>Fills the given template, e.g. to preview a template before saving it.</summary>
    string Build(CardListing listing, string template);
}
