using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Pacific.Core;
using Pacific.Infrastructure;

namespace Pacific.Api;

/// <summary><c>create-user</c>: adds a user, and its customer if needed.</summary>
public static class CreateUserCommand
{
    private const string Usage =
        "usage: create-user --customer <name> --user <name>\n"
        + "The password is read from a prompt, or from standard input. It is never an argument.";

    // The widths of the columns in databases/identity/.
    private const int MaxCustomerName = 200;
    private const int MaxUserName = 256;

    /// <summary>Returns the exit code: 0 on success, 1 if refused or failed, 2 for bad arguments.</summary>
    public static async Task<int> RunAsync(
        string[] args, IConfiguration configuration, Func<string?> readPassword, TextWriter output, TextWriter error)
    {
        if (!TryParse(args, out var customerName, out var userName))
        {
            // The arguments aren't echoed, in case one of them is a password.
            await error.WriteLineAsync(Usage);
            return 2;
        }

        var connectionString = configuration.GetConnectionString("Pacific");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            await error.WriteLineAsync("ConnectionStrings__Pacific is not set.");
            return 1;
        }

        try
        {
            // Read the keys before asking for a password, so that a bad setting is reported first.
            var hasher = new PepperedPasswordHasher(PepperConfiguration.Read(configuration));

            var connection = new SqlConnectionStringBuilder(connectionString);
            if (connection.InitialCatalog.Length == 0)
            {
                connection.InitialCatalog = "Pacific";
            }

            if (readPassword() is not { } password)
            {
                await error.WriteLineAsync("No password was entered, so no user was created.");
                return 1;
            }

            await using var context = new PacificDbContext(
                new DbContextOptionsBuilder<PacificDbContext>().UseSqlServer(connection.ConnectionString).Options);
            var provisioning = new UserProvisioning(new UserRepository(context), hasher);
            if (await provisioning.CreateUserAsync(customerName, userName, password) is { } refusal)
            {
                await error.WriteLineAsync(refusal);
                return 1;
            }
        }
        catch (Exception exception) when (FindDatabaseError(exception) is { } databaseError)
        {
            await error.WriteLineAsync($"The database refused: {databaseError.Message}");
            return 1;
        }
        // A bad pepper setting or connection string.
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException
            && exception.GetBaseException() is not DbException)
        {
            await error.WriteLineAsync(exception.Message);
            return 1;
        }

        await output.WriteLineAsync($"Created user '{userName}' for customer '{customerName}'.");
        return 0;
    }

    // EF Core wraps the database's error, which may itself wrap a socket error.
    private static DbException? FindDatabaseError(Exception? exception) =>
        exception as DbException ?? (exception is null ? null : FindDatabaseError(exception.InnerException));

    private static bool TryParse(string[] args, out string customerName, out string userName)
    {
        string? customer = null;
        string? user = null;
        customerName = userName = "";

        for (var i = 0; i < args.Length; i += 2)
        {
            var value = i + 1 < args.Length ? args[i + 1] : null;
            switch (args[i])
            {
                case "--customer" when customer is null && IsName(value, MaxCustomerName):
                    customer = value;
                    break;
                case "--user" when user is null && IsName(value, MaxUserName):
                    user = value;
                    break;
                default:
                    return false;
            }
        }

        if (customer is null || user is null)
        {
            return false;
        }

        (customerName, userName) = (customer, user);
        return true;
    }

    // Surrounding spaces are refused rather than trimmed, so that the name is stored as typed.
    private static bool IsName(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && value.Trim() == value;
}
