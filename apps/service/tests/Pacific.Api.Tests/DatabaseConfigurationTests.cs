using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Pacific.Api.Tests;

public class DatabaseConfigurationTests
{
    [Fact]
    public void Names_the_Pacific_database_if_none_is_named_and_keeps_the_other_settings()
    {
        var connection = Read("Server=db.example,1433;User Id=app;Connect Timeout=7");

        Assert.Equal("Pacific", connection.InitialCatalog);
        Assert.Equal("db.example,1433", connection.DataSource);
        Assert.Equal("app", connection.UserID);
        Assert.Equal(7, connection.ConnectTimeout);
    }

    [Theory]
    [InlineData("Server=localhost;Database=Other")]
    [InlineData("Server=localhost;Initial Catalog=Other")]
    public void Keeps_the_database_that_is_named(string value) =>
        Assert.Equal("Other", Read(value).InitialCatalog);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void A_missing_connection_string_is_refused_by_the_name_of_its_variable(string? value)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Read(value));

        Assert.Equal("ConnectionStrings__Pacific is not set.", exception.Message);
    }

    // create-user reports an ArgumentException as a bad setting.
    [Fact]
    public void A_malformed_connection_string_is_refused() =>
        Assert.Throws<ArgumentException>(() => Read("not a connection string"));

    private static SqlConnectionStringBuilder Read(string? value) =>
        new(DatabaseConfiguration.Read(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Pacific"] = value })
            .Build()));
}
