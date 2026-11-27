using EbaySellerTool.Migrations;
using Microsoft.Extensions.Configuration;

const string ConnectionStringName = "EbaySellerTool";
const int Success = 0;
const int Failure = 1;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

var connectionString = configuration.GetConnectionString(ConnectionStringName);

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine($"No connection string. Set ConnectionStrings:{ConnectionStringName} in appsettings.json or pass --ConnectionStrings:{ConnectionStringName}=\"...\".");
    return Failure;
}

try
{
    var scripts = MigrationScripts.LoadEmbedded(typeof(MigrationRunner).Assembly);
    var applied = await new MigrationRunner(connectionString, Console.Out).RunAsync(scripts, CancellationToken.None);

    Console.WriteLine(applied.Count == 0 ? "Database is up to date." : $"Done: applied {applied.Count} script(s).");
    return Success;
}
catch (MigrationFailedException exception)
{
    Console.Error.WriteLine(exception.Message);
    return Failure;
}
