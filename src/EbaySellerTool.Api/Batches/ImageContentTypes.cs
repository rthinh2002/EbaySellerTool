using Microsoft.AspNetCore.StaticFiles;

namespace EbaySellerTool.Api.Batches;

public static class ImageContentTypes
{
    private const string Fallback = "application/octet-stream";
    private static readonly FileExtensionContentTypeProvider Provider = new();

    public static string For(string filePath) => Provider.TryGetContentType(filePath, out var contentType) ? contentType : Fallback;
}
