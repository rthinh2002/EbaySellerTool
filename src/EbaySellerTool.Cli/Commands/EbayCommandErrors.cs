using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Ebay.Auth;
using Spectre.Console;

namespace EbaySellerTool.Cli.Commands;

internal static class EbayCommandErrors
{
    /// <summary>
    /// Runs a command that talks to eBay. A missing sign-in is invalid input (the user has to run <c>auth</c>);
    /// any other eBay failure counts as a failed command.
    /// </summary>
    public static async Task<int> HandleAsync(Func<Task<int>> command)
    {
        try
        {
            return await command();
        }
        catch (EbayNotSignedInException exception)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{exception.Message}[/]");
            return ExitCodes.InvalidInput;
        }
        catch (EbayApiException exception)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{exception.Message}[/]");
            return ExitCodes.ValidationFailed;
        }
    }
}
