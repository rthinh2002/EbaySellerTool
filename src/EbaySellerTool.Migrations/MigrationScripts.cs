using System.Reflection;
using System.Text.RegularExpressions;

namespace EbaySellerTool.Migrations;

public static partial class MigrationScripts
{
    private const string ScriptsFolderPrefix = "EbaySellerTool.Migrations.Scripts.";
    private const string SqlExtension = ".sql";

    /// <summary>
    /// Every script embedded in this assembly, in run order. Names start with a zero-padded number
    /// (0001_, 0002_ …), so ordinal order is run order.
    /// </summary>
    public static IReadOnlyList<MigrationScript> LoadEmbedded(Assembly assembly) =>
        [
            .. assembly.GetManifestResourceNames()
                .Where(resource => resource.StartsWith(ScriptsFolderPrefix, StringComparison.Ordinal)
                    && resource.EndsWith(SqlExtension, StringComparison.OrdinalIgnoreCase))
                .Select(resource => new MigrationScript(resource[ScriptsFolderPrefix.Length..], ReadResource(assembly, resource)))
                .OrderBy(script => script.Name, StringComparer.Ordinal)
        ];

    public static IReadOnlyList<MigrationScript> FindPending(IReadOnlyList<MigrationScript> scripts, IReadOnlySet<string> appliedNames) =>
        [.. scripts.Where(script => !appliedNames.Contains(script.Name))];

    /// <summary>
    /// Splits a script on lines containing only "GO". GO is a client-side batch separator (as in SSMS and sqlcmd),
    /// not T-SQL, so each batch has to be sent on its own.
    /// </summary>
    public static IReadOnlyList<string> SplitBatches(string sql) =>
        [.. BatchSeparator().Split(sql).Select(batch => batch.Trim()).Where(batch => batch.Length > 0)];

    private static string ReadResource(Assembly assembly, string resource)
    {
        using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex BatchSeparator();
}
