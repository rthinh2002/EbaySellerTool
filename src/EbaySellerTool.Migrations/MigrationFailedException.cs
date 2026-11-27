namespace EbaySellerTool.Migrations;

public sealed class MigrationFailedException(string scriptName, Exception innerException)
    : Exception($"Migration script {scriptName} failed and was rolled back: {innerException.Message}", innerException)
{
    public string ScriptName { get; } = scriptName;
}
