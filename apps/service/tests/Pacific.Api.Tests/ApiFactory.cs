using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Pacific.Api.Tests;

/// <summary>
/// The API with a pepper key made up for the run. These settings override the machine's user
/// secrets and environment variables.
/// </summary>
internal sealed class ApiFactory(
    string currentKeyId = ApiFactory.KeyId,
    string connectionString = ApiFactory.NoDatabase) : WebApplicationFactory<Program>
{
    private const string KeyId = "test";

    // Nothing listens on port 1, for the tests that never reach the database.
    private const string NoDatabase = "Server=localhost,1;User Id=sa;Password=x";

    // Made once, so that a host derived with WithWebHostBuilder shares it.
    private readonly string _key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Pacific"] = connectionString,
                ["Auth:Pepper:CurrentKeyId"] = currentKeyId,
                [$"Auth:Pepper:Keys:{KeyId}"] = _key,
            }));
}
