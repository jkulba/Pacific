using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Passwords;

public class PasswordRulesTests
{
    [Theory]
    [InlineData("fifteen chars!!")]
    [InlineData("spaces are fine in a password")]
    [InlineData("пароль с пробелами")]
    [InlineData("alllowercaseletters")] // no composition rules
    public void Acceptable_password_is_allowed(string password) =>
        Assert.Null(PasswordRules.Check(password, "alice"));

    [Theory]
    [InlineData(14, PasswordRuleViolation.TooShort)]
    [InlineData(15, null)]
    [InlineData(128, null)]
    [InlineData(129, PasswordRuleViolation.TooLong)]
    public void Length_must_be_15_to_128_characters(int length, PasswordRuleViolation? expected)
    {
        var password = string.Concat(Enumerable.Range(0, length).Select(i => (char)('a' + i % 23)));

        Assert.Equal(expected, PasswordRules.Check(password, "alice"));
    }

    [Fact]
    public void Length_counts_characters_rather_than_UTF16_units()
    {
        // Eight emoji are 16 UTF-16 units, and still only eight characters.
        var password = string.Concat(Enumerable.Repeat("\U0001F511", 8));

        Assert.Equal(PasswordRuleViolation.TooShort, PasswordRules.Check(password, "alice"));
    }

    [Theory]
    [InlineData("passwordpassword")]
    [InlineData("PasswordPassword")]
    [InlineData("123456789012345")]
    public void Blocklisted_password_is_rejected(string password) =>
        Assert.Equal(PasswordRuleViolation.Blocklisted, PasswordRules.Check(password, "alice"));

    [Theory]
    [InlineData("alice", "my name is alice, hello")]
    [InlineData("Alice", "my name is ALICE, hello")]
    [InlineData("zo\u00eb", "call me zoe\u0308 from now on")]
    public void Password_containing_the_user_name_is_rejected(string userName, string password) =>
        Assert.Equal(PasswordRuleViolation.ContainsUserName, PasswordRules.Check(password, userName));

    [Fact]
    public void Password_that_is_not_valid_Unicode_is_rejected() =>
        Assert.Equal(
            PasswordRuleViolation.InvalidCharacters,
            PasswordRules.Check("fifteen chars!!" + '\ud800', "alice"));

    // An empty name is contained in every password, so it is the caller's mistake.
    [Fact]
    public void Empty_user_name_is_refused() =>
        Assert.Throws<ArgumentException>(() => PasswordRules.Check("fifteen chars!!", ""));
}
