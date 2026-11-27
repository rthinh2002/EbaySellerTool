namespace EbaySellerTool.Migrations;

/// <param name="Name">File name, e.g. "0001_CreateBatchTables.sql"; recorded in the journal once applied.</param>
public sealed record MigrationScript(string Name, string Sql);
