using EbaySellerTool.Migrations;

namespace EbaySellerTool.Tests.Migrations;

public class MigrationScriptsTests
{
    [Fact]
    public void LoadEmbedded_ReturnsScriptsInNumberOrderWithFileNames()
    {
        var scripts = MigrationScripts.LoadEmbedded(typeof(MigrationRunner).Assembly);

        Assert.Equal("0001_CreateBatchTables.sql", scripts[0].Name);
        Assert.Equal(scripts.Select(script => script.Name).Order(StringComparer.Ordinal), scripts.Select(script => script.Name));
        Assert.Contains("CREATE TABLE dbo.Batches", scripts[0].Sql);
    }

    [Fact]
    public void FindPending_SkipsScriptsAlreadyInTheJournal()
    {
        MigrationScript[] scripts = [new("0001_A.sql", "a"), new("0002_B.sql", "b"), new("0003_C.sql", "c")];

        var pending = MigrationScripts.FindPending(scripts, new HashSet<string> { "0001_A.sql", "0003_C.sql" });

        Assert.Equal(["0002_B.sql"], pending.Select(script => script.Name));
    }

    [Fact]
    public void SplitBatches_SplitsOnGoLinesOnly()
    {
        const string sql = """
            CREATE TABLE dbo.A (Id int);
            GO
            CREATE INDEX IX_GoodName ON dbo.A (Id);
              go
            SELECT 'GO is not a separator here';
            """;

        var batches = MigrationScripts.SplitBatches(sql);

        Assert.Equal(3, batches.Count);
        Assert.Equal("CREATE INDEX IX_GoodName ON dbo.A (Id);", batches[1]);
        Assert.Contains("'GO is not a separator here'", batches[2]);
    }

    [Fact]
    public void SplitBatches_ScriptWithoutGo_IsOneBatch()
    {
        Assert.Single(MigrationScripts.SplitBatches("SELECT 1;\nSELECT 2;"));
    }
}
