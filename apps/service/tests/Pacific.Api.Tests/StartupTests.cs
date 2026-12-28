namespace Pacific.Api.Tests;

public class StartupTests
{
    [Fact]
    public async Task Api_does_not_start_without_its_current_pepper_key()
    {
        await using var factory = new ApiFactory(currentKeyId: "not-configured");

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("Auth__Pepper__Keys__not-configured", exception.Message);
    }

    [Fact]
    public async Task Api_does_not_start_without_its_connection_string()
    {
        await using var factory = new ApiFactory(connectionString: "");

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("ConnectionStrings__Pacific", exception.Message);
    }
}
