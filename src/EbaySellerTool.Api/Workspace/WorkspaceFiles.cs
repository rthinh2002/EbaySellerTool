using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Workspace;

/// <summary>Saves uploads into the workspace and finds card images by file name only, never by a caller-supplied path.</summary>
public sealed partial class WorkspaceFiles(IOptions<WorkspaceOptions> options, TimeProvider timeProvider)
{
    private const string ScansFolder = "scans";
    private const string ImagesFolder = "images";

    private readonly string _root = Path.GetFullPath(options.Value.Root);

    public string ScansDirectory => Directory.CreateDirectory(Path.Combine(_root, ScansFolder)).FullName;

    public string ImagesDirectory => Directory.CreateDirectory(Path.Combine(_root, ImagesFolder)).FullName;

    public async Task<string> SaveScanAsync(IFormFile upload, CancellationToken cancellationToken) =>
        await SaveAsync(upload, ScansDirectory, cancellationToken);

    public async Task<string> SaveImageAsync(IFormFile upload, CancellationToken cancellationToken) =>
        await SaveAsync(upload, ImagesDirectory, cancellationToken);

    /// <returns>The image's full path, or null when the name isn't a plain file name or the file doesn't exist.</returns>
    public string? FindImage(string fileName)
    {
        if (fileName != Path.GetFileName(fileName) || fileName.Length == 0)
        {
            return null;
        }

        var path = Path.Combine(ImagesDirectory, fileName);
        return File.Exists(path) ? path : null;
    }

    private async Task<string> SaveAsync(IFormFile upload, string directory, CancellationToken cancellationToken)
    {
        // A timestamp prefix keeps re-uploads of "scan.jpg" from overwriting earlier ones.
        var fileName = $"{timeProvider.GetLocalNow():yyyyMMdd_HHmmss}_{SafeFileName(upload.FileName)}";
        var path = Path.Combine(directory, fileName);

        await using var stream = File.Create(path);
        await upload.CopyToAsync(stream, cancellationToken);

        return path;
    }

    private static string SafeFileName(string uploadedName) =>
        UnsafeCharacters().Replace(Path.GetFileName(uploadedName), "_");

    [GeneratedRegex(@"[^A-Za-z0-9._-]")]
    private static partial Regex UnsafeCharacters();
}
