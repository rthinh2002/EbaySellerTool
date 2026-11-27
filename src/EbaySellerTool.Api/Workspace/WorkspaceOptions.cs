namespace EbaySellerTool.Api.Workspace;

/// <summary>
/// The folder the app keeps image files in: uploaded scans in <c>scans/</c> and card images in <c>images/</c>.
/// Card data itself lives in the database.
/// </summary>
public sealed class WorkspaceOptions
{
    public const string SectionName = "Workspace";

    public string Root { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EbaySellerTool", "workspace");
}
