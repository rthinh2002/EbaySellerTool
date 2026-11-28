namespace EbaySellerTool.Core.Configuration;

public sealed class ListingDefaultsOptions
{
    public const string SectionName = "ListingDefaults";

    public string CategoryId { get; set; } = string.Empty;
    public string MerchantLocationKey { get; set; } = string.Empty;
    public string FulfillmentPolicyId { get; set; } = string.Empty;
    public string PaymentPolicyId { get; set; } = string.Empty;
    public string ReturnPolicyId { get; set; } = string.Empty;

    /// <summary>Optional HTML description template file. The built-in template is used when this and <see cref="DescriptionTemplate"/> are blank.</summary>
    public string DescriptionTemplatePath { get; set; } = string.Empty;

    /// <summary>Optional HTML description template text (set from the app's Settings); takes precedence over <see cref="DescriptionTemplatePath"/>.</summary>
    public string DescriptionTemplate { get; set; } = string.Empty;

    public IReadOnlyList<string> GetMissingRequiredSettings()
    {
        (string Name, string Value)[] requiredSettings =
        [
            (nameof(CategoryId), CategoryId),
            (nameof(MerchantLocationKey), MerchantLocationKey),
            (nameof(FulfillmentPolicyId), FulfillmentPolicyId),
            (nameof(PaymentPolicyId), PaymentPolicyId),
            (nameof(ReturnPolicyId), ReturnPolicyId)
        ];

        return [.. requiredSettings.Where(setting => string.IsNullOrWhiteSpace(setting.Value)).Select(setting => $"{SectionName}:{setting.Name}")];
    }
}
