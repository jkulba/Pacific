using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Pacific.Api.Tests;

/// <summary>
/// The API with a pepper key made up for the run. These settings override the machine's user
/// secrets and environment variables.
/// </summary>
internal sealed class ApiFactory(string currentKeyId = ApiFactory.KeyId) : WebApplicationFactory<Program>
{
    private const string KeyId = "test";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Auth:Pepper:CurrentKeyId"] = currentKeyId,
                [$"Auth:Pepper:Keys:{KeyId}"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            }));
}
