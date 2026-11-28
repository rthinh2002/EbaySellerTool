namespace EbaySellerTool.Api.Settings;

/// <param name="Id">The value to save, e.g. a policy ID or a merchant location key.</param>
public sealed record ChoiceDto(string Id, string Label);
