using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Pacific.Infrastructure;

namespace Pacific.Infrastructure.Tests;

/// <summary>
/// A throwaway database on a real SQL Server, built from the scripts in databases/identity/
/// and dropped afterwards.
/// </summary>
public class TestDatabase : IAsyncLifetime
{
    // The UserSecretsId of Pacific.Api, so that a developer sets the connection string once.
    private const string UserSecretsId = "pacific-api";

    private readonly string _name;
    private string _server = "";

    public TestDatabase()
        : this("Pacific_test_")
    {
    }

    private TestDatabase(string prefix) => _name = prefix + Guid.NewGuid().ToString("N");

    /// <summary>A database whose name the scripts don't recognise, with nothing run in it.</summary>
    public static async Task<TestDatabase> CreateUnrelatedAsync()
    {
        var database = new TestDatabase("Unrelated_test_");
        await database.CreateAsync();
        return database;
    }

    /// <summary>For code that opens its own connection to this database.</summary>
    public string DatabaseConnectionString => ConnectionString(_name);

    public PacificDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PacificDbContext>().UseSqlServer(DatabaseConnectionString).Options);

    public async ValueTask InitializeAsync()
    {
        await CreateAsync();

        // Twice, because the scripts promise to be safe to run again.
        foreach (var script in Scripts.Concat(Scripts))
        {
            await RunScriptAsync(script);
        }
    }

    private async Task CreateAsync()
    {
        // The environment variable, which CI sets, overrides the user secret.
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(UserSecretsId)
            .AddEnvironmentVariables()
            .Build();
        _server = configuration.GetConnectionString("Pacific") is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                "Set ConnectionStrings:Pacific in the user secrets of Pacific.Api, or the "
                + "ConnectionStrings__Pacific environment variable, to a SQL Server connection string. "
                + "These tests create and drop their own database. See apps/service/README.md.");

        await ExecuteAsync("master", $"CREATE DATABASE [{_name}]");
    }

    /// <summary>The table scripts from databases/identity/, in the order they run.</summary>
    public static IReadOnlyList<string> Scripts { get; } =
        [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "identity"), "*.sql").Order(StringComparer.Ordinal)];

    public async Task RunScriptAsync(string script)
    {
        var sql = await File.ReadAllTextAsync(script);
        var batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        await ExecuteAsync(_name, batches.Where(batch => !string.IsNullOrWhiteSpace(batch)).ToArray());
    }

    public async ValueTask DisposeAsync()
    {
        if (_server.Length == 0)
        {
            return;
        }

        SqlConnection.ClearAllPools();
        await ExecuteAsync(
            "master",
            $"IF DB_ID(N'{_name}') IS NOT NULL BEGIN "
            + $"ALTER DATABASE [{_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_name}]; END");
    }

    private string ConnectionString(string database) =>
        new SqlConnectionStringBuilder(_server) { InitialCatalog = database }.ConnectionString;

    private async Task ExecuteAsync(string database, params string[] batches)
    {
        await using var connection = new SqlConnection(ConnectionString(database));
        await connection.OpenAsync();
        foreach (var batch in batches)
        {
            await using var command = new SqlCommand(batch, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
