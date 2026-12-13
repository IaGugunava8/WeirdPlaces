using DbUp;
using DbUp.Engine;
using DbUp.Support;
using Microsoft.Extensions.Configuration;

// Applies /database scripts to the database:
//   schema/*.sql  run once each, in name order, recorded in dbo.SchemaVersions
//   seed/*.sql    run every time (they are written to be re-runnable)
//
// Connection string, first match wins:
//   --ConnectionStrings:WeirdPlaces "<cs>"   command line
//   ConnectionStrings__WeirdPlaces            environment variable
//   dotnet user-secrets (shared with the API, id "weird-places-dev")

var configuration = new ConfigurationBuilder()
    .AddUserSecrets("weird-places-dev")
    .AddEnvironmentVariables()
    .AddCommandLine(args)
    .Build();

var connectionString = configuration.GetConnectionString("WeirdPlaces");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Connection string 'WeirdPlaces' is not configured. See backend/README.md.");
    return 1;
}

var scriptsRoot = Path.Combine(AppContext.BaseDirectory, "database");

EnsureDatabase.For.SqlDatabase(connectionString);

var upgrader = DeployChanges.To
    .SqlDatabase(connectionString)
    .WithScriptsFromFileSystem(
        Path.Combine(scriptsRoot, "schema"),
        new SqlScriptOptions { ScriptType = ScriptType.RunOnce, RunGroupOrder = 1 })
    .WithScriptsFromFileSystem(
        Path.Combine(scriptsRoot, "seed"),
        new SqlScriptOptions { ScriptType = ScriptType.RunAlways, RunGroupOrder = 2 })
    .WithTransactionPerScript()
    .LogToConsole()
    .Build();

var result = upgrader.PerformUpgrade();
if (!result.Successful)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.Error.WriteLine(result.Error);
    Console.ResetColor();
    return 1;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Database is up to date.");
Console.ResetColor();
return 0;
