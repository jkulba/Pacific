using System.Security.Cryptography;
using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Passwords;

public class PepperKeysTests
{
    private static readonly string Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    [Fact]
    public void Current_key_is_read_from_base64()
    {
        var keys = PepperKeys.Parse("k1", new Dictionary<string, string?> { ["k1"] = Key });

        Assert.Equal("k1", keys.CurrentKeyId);
        Assert.Equal(Convert.FromBase64String(Key), keys.Current);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Missing_current_key_id_is_rejected(string? currentKeyId) =>
        AssertRejected(currentKeyId, new() { ["k1"] = Key }, "Auth__Pepper__CurrentKeyId");

    [Fact]
    public void Current_key_that_is_not_configured_is_rejected() =>
        AssertRejected("k2", new() { ["k1"] = Key }, "Auth__Pepper__Keys__k2");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not base64!")]
    [InlineData("c2hvcnQ=")] // 5 bytes
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")] // 33 bytes
    public void Malformed_key_is_rejected(string? value) =>
        AssertRejected("k1", new() { ["k1"] = value }, "Auth__Pepper__Keys__k1");

    [Fact]
    public void Malformed_older_key_is_rejected() =>
        AssertRejected("k2", new() { ["k1"] = "c2hvcnQ=", ["k2"] = Key }, "Auth__Pepper__Keys__k1");

    // The PepperKeyId column is nvarchar(64).
    [Fact]
    public void Key_id_longer_than_its_column_is_rejected()
    {
        var id = new string('k', 65);

        AssertRejected(id, new() { [id] = Key }, "64");
    }

    private static void AssertRejected(string? currentKeyId, Dictionary<string, string?> keys, string named)
    {
        var exception = Assert.Throws<InvalidOperationException>(() => PepperKeys.Parse(currentKeyId, keys));

        Assert.Contains(named, exception.Message);
        Assert.DoesNotContain(Key, exception.Message);
    }
}
