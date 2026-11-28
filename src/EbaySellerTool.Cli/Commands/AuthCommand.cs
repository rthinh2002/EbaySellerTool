using System.CommandLine;
using System.Diagnostics;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay.Auth;
using Microsoft.Extensions.Options;
using Spectre.Console;

namespace EbaySellerTool.Cli.Commands;

internal sealed class AuthCommand(IEbaySignInService signInService, IOptions<EbayOptions> ebayOptions) : ICliCommand
{
    private readonly EbayOptions _ebay = ebayOptions.Value;

    public Command Build()
    {
        var command = new Command("auth", "Sign in to eBay and let the tool manage your listings. Needed once every 18 months.");
        command.SetAction((_, cancellationToken) => ExecuteAsync(cancellationToken));

        return command;
    }

    private async Task<int> ExecuteAsync(CancellationToken cancellationToken)
    {
        var missingSettings = signInService.GetMissingAppSettings();

        if (missingSettings.Count > 0)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]Missing eBay app settings:[/] {string.Join(", ", missingSettings)}");
            AnsiConsole.MarkupLine("Add them with [bold]dotnet user-secrets[/] (see the README).");
            return ExitCodes.InvalidInput;
        }

        var attempt = signInService.Start();

        ShowInstructions(attempt.ConsentUrl);
        OpenInBrowser(attempt.ConsentUrl);

        var result = await CompleteAsync(attempt, cancellationToken);

        if (!result.IsSuccess)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{result.Error}[/]");
            return ExitCodes.InvalidInput;
        }

        AnsiConsole.MarkupLineInterpolated(
            $"[green]Signed in to eBay {_ebay.Environment}.[/] The sign-in lasts until {result.ExpiresAt!.Value.LocalDateTime:d MMM yyyy}.");

        return ExitCodes.Success;
    }

    private async Task<SignInResult> CompleteAsync(SignInAttempt attempt, CancellationToken cancellationToken)
    {
        while (true)
        {
            var pastedAddress = AnsiConsole.Ask<string>("Address of the page after clicking Agree:");
            var result = await signInService.CompleteAsync(attempt, pastedAddress, cancellationToken);

            if (result.IsSuccess || !result.CanPasteAgain)
            {
                return result;
            }

            AnsiConsole.MarkupLineInterpolated($"[red]{result.Error}[/]");
        }
    }

    private void ShowInstructions(Uri consentUrl)
    {
        AnsiConsole.MarkupLineInterpolated($"Signing in to eBay [bold]{_ebay.Environment}[/].");

        if (_ebay.Environment == EbayEnvironment.Sandbox)
        {
            AnsiConsole.MarkupLine("[yellow]Use your Sandbox test user, not your real eBay account.[/]");
        }

        AnsiConsole.MarkupLine("1. Sign in on the page that opens in your browser and click [bold]Agree[/].");
        AnsiConsole.MarkupLine("2. Copy the full address of the page you land on and paste it below.");
        AnsiConsole.MarkupLine("If the browser doesn't open, visit:");
        AnsiConsole.WriteLine(consentUrl.AbsoluteUri);
    }

    private static void OpenInBrowser(Uri url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            AnsiConsole.MarkupLine("[yellow]Couldn't open a browser automatically; use the link above.[/]");
        }
    }
}
