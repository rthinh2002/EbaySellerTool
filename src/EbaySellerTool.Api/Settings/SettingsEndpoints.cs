using EbaySellerTool.Core.Descriptions;

namespace EbaySellerTool.Api.Settings;

/// <summary>Settings saved in the app. Every write returns the settings now in effect.</summary>
public static class SettingsEndpoints
{
    public static IEndpointRouteBuilder MapSettingsEndpoints(this IEndpointRouteBuilder routes)
    {
        var settings = routes.MapGroup("/settings");

        settings.MapGet("/", (SettingsQuery query, CancellationToken token) => query.GetAsync(token));

        settings.MapPut("/listing", (ListingSettingsRequest request, AppSettingsStore store, SettingsQuery query, CancellationToken token) =>
            SaveAsync(store, query, ToSettings(request), token));

        settings.MapPut("/description-template", (DescriptionTemplateRequest request, AppSettingsStore store, SettingsQuery query, CancellationToken token) =>
            string.IsNullOrWhiteSpace(request.Html)
                ? Task.FromResult(Required("html", "The template can't be empty. Use Reset to go back to the built-in template."))
                : SaveAsync(store, query, new() { [SettingKeys.DescriptionTemplate] = request.Html }, token));

        settings.MapDelete("/description-template", (AppSettingsStore store, SettingsQuery query, CancellationToken token) =>
            SaveAsync(store, query, new() { [SettingKeys.DescriptionTemplate] = null }, token));

        settings.MapPost("/description-template/preview", (DescriptionTemplateRequest request, IListingDescriptionBuilder builder) =>
            new DescriptionPreviewDto(builder.Build(DescriptionTemplates.SampleListing, request.Html ?? string.Empty)));

        settings.MapPut("/card-reading", (CardReadingKeyRequest request, AppSettingsStore store, SettingsQuery query, CancellationToken token) =>
            string.IsNullOrWhiteSpace(request.ApiKey)
                ? Task.FromResult(Required("apiKey", "Paste your Anthropic API key."))
                : SaveAsync(store, query, new() { [SettingKeys.CardReadingApiKey] = request.ApiKey }, token));

        settings.MapDelete("/card-reading", (AppSettingsStore store, SettingsQuery query, CancellationToken token) =>
            SaveAsync(store, query, new() { [SettingKeys.CardReadingApiKey] = null }, token));

        return routes;
    }

    private static async Task<IResult> SaveAsync(
        AppSettingsStore store, SettingsQuery query, Dictionary<SettingKey, string?> values, CancellationToken token)
    {
        await store.SaveAsync(values, token);
        return Results.Ok(await query.GetAsync(token));
    }

    private static Dictionary<SettingKey, string?> ToSettings(ListingSettingsRequest request) => new()
    {
        [SettingKeys.CategoryId] = request.CategoryId,
        [SettingKeys.FulfillmentPolicyId] = request.FulfillmentPolicyId,
        [SettingKeys.PaymentPolicyId] = request.PaymentPolicyId,
        [SettingKeys.ReturnPolicyId] = request.ReturnPolicyId,
        [SettingKeys.MerchantLocationKey] = request.MerchantLocationKey
    };

    private static IResult Required(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
