using Microsoft.Data.SqlClient;

namespace Pacific.Api;

internal static class DatabaseConfiguration
{
    /// <summary>The connection string, naming the Pacific database unless it names another.</summary>
    public static string Read(IConfiguration configuration)
    {
        var value = configuration.GetConnectionString("Pacific");
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("ConnectionStrings__Pacific is not set.");
        }

        var connection = new SqlConnectionStringBuilder(value);
        if (connection.InitialCatalog.Length == 0)
        {
            connection.InitialCatalog = "Pacific";
        }

        return connection.ConnectionString;
    }
}
