namespace EbaySellerTool.Api.Settings;

public enum DescriptionTemplateSource
{
    /// <summary>The built-in template.</summary>
    Default,

    /// <summary>The file named by ListingDefaults:DescriptionTemplatePath.</summary>
    File,

    /// <summary>Edited and saved in the app.</summary>
    App
}
