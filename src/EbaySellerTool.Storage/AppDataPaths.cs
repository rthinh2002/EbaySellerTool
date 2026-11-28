using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Storage;

public static class AppDataPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EbaySellerTool");

    public static string GetFilePath(string fileName)
    {
        Directory.CreateDirectory(Root);
        return Path.Combine(Root, fileName);
    }

    /// <summary>A file kept separately per eBay environment, e.g. <c>token.sandbox.bin</c> for name "token" and extension ".bin".</summary>
    public static string GetEnvironmentFilePath(string name, EbayEnvironment environment, string extension) =>
        GetFilePath($"{name}.{environment.ToString().ToLowerInvariant()}{extension}");
}
