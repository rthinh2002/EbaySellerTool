using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Workspace;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Recognition;
using EbaySellerTool.Core.Scanning;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Scans;

public static class ScanEndpoints
{
    // A 600 DPI A4 scan is about 50 MB, and several can be uploaded at once.
    public const long MaxUploadBytes = 1024L * 1024 * 1024;

    public static IEndpointRouteBuilder MapScanEndpoints(this IEndpointRouteBuilder routes)
    {
        var scans = routes.MapGroup("/scans");

        scans.MapPost("/", SplitScansAsync)
            .DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxUploadBytes));

        scans.MapGet("/images/{fileName}", (string fileName, WorkspaceFiles workspace) =>
            workspace.FindImage(fileName) is { } path
                ? Results.File(path, ImageContentTypes.For(path))
                : Results.NotFound());

        scans.MapPost("/images/{fileName}/recognize", RecognizeAsync);

        return routes;
    }

    private static async Task<IResult> SplitScansAsync(
        IFormFileCollection files, IScanSplitter scanSplitter, WorkspaceFiles workspace, CancellationToken token)
    {
        if (files.Count == 0)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["files"] = ["Choose at least one scan."] });
        }

        var results = new List<ScanResultDto>();

        foreach (var file in files)
        {
            results.Add(await SplitScanAsync(file, scanSplitter, workspace, token));
        }

        return Results.Ok(results);
    }

    private static async Task<ScanResultDto> SplitScanAsync(IFormFile file, IScanSplitter scanSplitter, WorkspaceFiles workspace, CancellationToken token)
    {
        if (!ScanSplitter.SupportedScanExtensions.Contains(Path.GetExtension(file.FileName)))
        {
            return new ScanResultDto(file.FileName, "Not a supported scan. Use JPG, PNG, BMP or TIFF.", []);
        }

        var scanPath = await workspace.SaveScanAsync(file, token);
        var result = scanSplitter.Split(scanPath, workspace.ImagesDirectory);

        return new ScanResultDto(
            file.FileName,
            result.Error,
            [.. result.Cards.Select(card => new ScannedImageDto(Path.GetFileName(card.FilePath), card.Width, card.Height))]);
    }

    private static async Task<IResult> RecognizeAsync(
        string fileName,
        WorkspaceFiles workspace,
        ICardRecognizer recognizer,
        IOptionsSnapshot<CardRecognitionOptions> recognitionOptions,
        CancellationToken token)
    {
        if (!recognitionOptions.Value.HasApiKey)
        {
            return Results.Problem("Add an Anthropic API key to read card details.", statusCode: StatusCodes.Status409Conflict);
        }

        if (workspace.FindImage(fileName) is not { } imagePath)
        {
            return Results.NotFound();
        }

        var result = await recognizer.RecognizeAsync(imagePath, token);
        return Results.Ok(new RecognitionResultDto(result.Card, result.Error));
    }
}
