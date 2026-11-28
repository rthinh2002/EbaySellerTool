using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Ebay.Account;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Core.Ebay.Inventory;
using EbaySellerTool.Core.Ebay.Stores;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Settings;

/// <summary>Settings that talk to eBay: signing in, business policies, inventory locations and store categories.</summary>
public static class EbayAccountEndpoints
{
    private const string NoPendingSignInMessage = "That sign-in has expired or wasn't started here. Start the sign-in again.";

    public static IEndpointRouteBuilder MapEbayAccountEndpoints(this IEndpointRouteBuilder routes)
    {
        var ebay = routes.MapGroup("/settings/ebay");

        ebay.MapPost("/sign-in", (IEbaySignInService signInService, PendingSignIn pendingSignIn) =>
        {
            var missingSettings = signInService.GetMissingAppSettings();

            if (missingSettings.Count > 0)
            {
                return Conflict($"Add the eBay app keys to user-secrets first: {string.Join(", ", missingSettings)}.");
            }

            var attempt = signInService.Start();
            pendingSignIn.Set(attempt);
            return Results.Ok(new SignInStartedDto(attempt.ConsentUrl));
        });

        ebay.MapPost("/sign-in/complete", CompleteSignInAsync);

        ebay.MapGet("/account", (EbayAccountChoices choices, CancellationToken token) =>
            CallEbayAsync(async () => Results.Ok(await choices.LoadAsync(token))));

        ebay.MapPost("/business-policies/opt-in", (IEbayAccountClient accountClient, CancellationToken token) =>
            CallEbayAsync(async () =>
            {
                await accountClient.OptInToBusinessPoliciesAsync(token);
                return Results.NoContent();
            }));

        ebay.MapPost("/locations", CreateLocationAsync);

        ebay.MapPost("/store-categories/refresh", (IStoreCategoryCatalog catalog, SettingsQuery query, CancellationToken token) =>
            CallEbayAsync(async () =>
            {
                await catalog.RefreshAsync(token);
                return Results.Ok(await query.GetAsync(token));
            }));

        return routes;
    }

    private static async Task<IResult> CompleteSignInAsync(
        CompleteSignInRequest request,
        IEbaySignInService signInService,
        PendingSignIn pendingSignIn,
        SettingsQuery query,
        CancellationToken token)
    {
        if (pendingSignIn.Find() is not { } attempt)
        {
            return Conflict(NoPendingSignInMessage);
        }

        var result = await signInService.CompleteAsync(attempt, request.RedirectUrl ?? string.Empty, token);

        if (result.IsSuccess || !result.CanPasteAgain)
        {
            pendingSignIn.Clear();
        }

        return result.IsSuccess
            ? Results.Ok(await query.GetAsync(token))
            : Results.Problem(result.Error, statusCode: StatusCodes.Status400BadRequest);
    }

    private static Task<IResult> CreateLocationAsync(
        CreateLocationRequest request,
        IEbayLocationClient locationClient,
        EbayAccountChoices choices,
        IOptions<EbayOptions> ebayOptions,
        CancellationToken token)
    {
        string?[] requiredValues = [request.Key, request.Name, request.Suburb, request.State, request.Postcode];

        if (requiredValues.Any(string.IsNullOrWhiteSpace))
        {
            return Task.FromResult(Results.ValidationProblem(
                new Dictionary<string, string[]> { ["location"] = ["Fill in the key, name, suburb, state and postcode."] }));
        }

        var location = new InventoryLocation(
            request.Key.Trim(),
            request.Name.Trim(),
            request.Suburb.Trim(),
            request.State.Trim().ToUpperInvariant(),
            request.Postcode.Trim(),
            ebayOptions.Value.CountryCode);

        return CallEbayAsync(async () =>
        {
            await locationClient.CreateLocationAsync(location, token);
            return Results.Ok(await choices.LoadAsync(token));
        });
    }

    // A missing sign-in is something the seller can fix here (409); any other eBay failure is eBay's answer (502).
    private static async Task<IResult> CallEbayAsync(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (EbayNotSignedInException exception)
        {
            return Conflict(exception.Message);
        }
        catch (EbayApiException exception)
        {
            return Results.Problem(exception.Message, statusCode: StatusCodes.Status502BadGateway);
        }
    }

    private static IResult Conflict(string message) => Results.Problem(message, statusCode: StatusCodes.Status409Conflict);
}
