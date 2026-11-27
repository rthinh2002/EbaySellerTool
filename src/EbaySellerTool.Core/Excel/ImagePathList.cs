namespace EbaySellerTool.Core.Excel;

public static class ImagePathList
{
    private static readonly char[] Separators = [ListingColumns.ImagePathSeparator, '\n', '\r'];

    /// <summary>
    /// Reads an Images cell: paths separated by "|" or line breaks, relative ones resolved from
    /// <paramref name="baseDirectory"/>. Surrounding quotes are dropped so paths pasted from Explorer's
    /// "Copy as path" work.
    /// </summary>
    public static IReadOnlyList<string> Parse(string? text, string baseDirectory)
    {
        if (text is null)
        {
            return [];
        }

        return
        [
            .. text.Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(path => path.Trim('"'))
                .Where(path => path.Length > 0)
                .Select(path => Path.GetFullPath(path, baseDirectory))
        ];
    }
}
