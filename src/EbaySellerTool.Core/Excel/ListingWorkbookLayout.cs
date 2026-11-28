using ClosedXML.Excel;

namespace EbaySellerTool.Core.Excel;

public static class ListingWorkbookLayout
{
    public const string CardsSheetName = "Cards";
    public const string InstructionsSheetName = "Instructions";
    public const string ListsSheetName = "Lists";

    /// <summary>The <see cref="CardsSheetName"/> sheet, or the first sheet when the workbook has none by that name.</summary>
    public static IXLWorksheet FindCardsSheet(XLWorkbook workbook) =>
        workbook.TryGetWorksheet(CardsSheetName, out var worksheet) ? worksheet : workbook.Worksheet(1);
}
