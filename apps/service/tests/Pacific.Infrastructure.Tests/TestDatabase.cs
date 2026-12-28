using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Pacific.Infrastructure;

namespace Pacific.Infrastructure.Tests;

/// <summary>
/// A throwaway database on a real SQL Server, built from the scripts in databases/identity/
/// and dropped afterwards.
/// </summary>
public sealed class TestDatabase : IAsyncLifetime
{
    private const string Variable = "ConnectionStrings__Pacific";

    private readonly string _name = $"Pacific_test_{Guid.NewGuid():N}";
    private string _server = "";

    public PacificDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<PacificDbContext>().UseSqlServer(ConnectionString(_name)).Options);

    public async ValueTask InitializeAsync()
    {
        _server = Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Set the {Variable} environment variable to a SQL Server connection string. "
                + "These tests create and drop their own database. See apps/service/README.md.");

        await ExecuteAsync("master", $"CREATE DATABASE [{_name}]");

        var scripts = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "identity"), "*.sql")
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Twice, because the scripts promise to be safe to run again.
        foreach (var script in scripts.Concat(scripts))
        {
            var sql = await File.ReadAllTextAsync(script);
            var batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            await ExecuteAsync(_name, batches.Where(batch => !string.IsNullOrWhiteSpace(batch)).ToArray());
        }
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
