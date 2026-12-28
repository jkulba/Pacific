using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pacific.Api.Tests;

public class HealthTests
{
    [Fact]
    public async Task Health_endpoint_returns_ok()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
