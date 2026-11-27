using EbaySellerTool.Core.Excel;

namespace EbaySellerTool.Core.Import;

public interface IListingImportService
{
    ListingImportResult Import(string filePath);

    /// <summary>
    /// Parses and validates rows that didn't come from a sheet (for example cards stored in a database),
    /// using the same rules as <see cref="Import"/>.
    /// </summary>
    /// <param name="imageBaseDirectory">Folder that relative image paths are resolved from.</param>
    ListingImportResult ImportRows(IReadOnlyList<ListingRow> rows, string imageBaseDirectory);
}
