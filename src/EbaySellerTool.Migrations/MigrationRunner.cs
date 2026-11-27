using Microsoft.Data.SqlClient;

namespace EbaySellerTool.Migrations;

/// <summary>
/// Brings a SQL Server database up to date: creates it if missing, then runs each script not yet recorded in
/// <c>dbo.SchemaMigrations</c>, inside a transaction together with its journal row, so a failed script leaves no trace.
/// </summary>
public sealed class MigrationRunner(string connectionString, TextWriter log)
{
    private const string MasterDatabase = "master";

    private const string CreateJournalSql = """
        IF OBJECT_ID(N'dbo.SchemaMigrations', N'U') IS NULL
            CREATE TABLE dbo.SchemaMigrations (
                ScriptName nvarchar(260) NOT NULL CONSTRAINT PK_SchemaMigrations PRIMARY KEY,
                AppliedAt datetimeoffset NOT NULL CONSTRAINT DF_SchemaMigrations_AppliedAt DEFAULT SYSDATETIMEOFFSET()
            );
        """;

    public async Task<IReadOnlyList<string>> RunAsync(IReadOnlyList<MigrationScript> scripts, CancellationToken cancellationToken)
    {
        await EnsureDatabaseExistsAsync(cancellationToken);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, null, CreateJournalSql, cancellationToken);

        var applied = await ReadAppliedNamesAsync(connection, cancellationToken);
        var pending = MigrationScripts.FindPending(scripts, applied);

        log.WriteLine($"{applied.Count} script(s) already applied, {pending.Count} to run.");

        foreach (var script in pending)
        {
            await ApplyAsync(connection, script, cancellationToken);
            log.WriteLine($"Applied {script.Name}");
        }

        return [.. pending.Select(script => script.Name)];
    }

    private async Task EnsureDatabaseExistsAsync(CancellationToken cancellationToken)
    {
        var target = new SqlConnectionStringBuilder(connectionString);
        var databaseName = target.InitialCatalog;
        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = MasterDatabase };

        await using var connection = new SqlConnection(master.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var exists = new SqlCommand("SELECT DB_ID(@name)", connection);
        exists.Parameters.AddWithValue("@name", databaseName);

        if (await exists.ExecuteScalarAsync(cancellationToken) is DBNull or null)
        {
            // Database names can't be parameters; QUOTENAME-style bracket escaping keeps the name literal.
            await ExecuteAsync(connection, null, $"CREATE DATABASE [{databaseName.Replace("]", "]]")}]", cancellationToken);
            log.WriteLine($"Created database {databaseName}");
        }
    }

    private static async Task<IReadOnlySet<string>> ReadAppliedNamesAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand("SELECT ScriptName FROM dbo.SchemaMigrations", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var names = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static async Task ApplyAsync(SqlConnection connection, MigrationScript script, CancellationToken cancellationToken)
    {
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            foreach (var batch in MigrationScripts.SplitBatches(script.Sql))
            {
                await ExecuteAsync(connection, transaction, batch, cancellationToken);
            }

            await using var record = new SqlCommand("INSERT INTO dbo.SchemaMigrations (ScriptName) VALUES (@name)", connection, transaction);
            record.Parameters.AddWithValue("@name", script.Name);
            await record.ExecuteNonQueryAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (SqlException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new MigrationFailedException(script.Name, exception);
        }
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction? transaction, string sql, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
