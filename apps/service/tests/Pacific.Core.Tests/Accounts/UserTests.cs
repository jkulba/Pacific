using Pacific.Core.Accounts;
using Pacific.Core.Passwords;

namespace Pacific.Core.Tests.Accounts;

public class UserTests
{
    [Fact]
    public void Password_is_held_in_the_two_stored_properties()
    {
        var user = NewUser(new HashedPassword([1, 2, 3], "k1"));

        user.Password = new HashedPassword([4, 5], "k2");

        Assert.Equal([4, 5], user.PasswordHash);
        Assert.Equal("k2", user.PepperKeyId);
        Assert.Equal(new HashedPassword(user.PasswordHash, "k2"), user.Password);
    }

    private static User NewUser(HashedPassword password) =>
        new() { CustomerId = 1, UserName = "ada", Password = password, SecurityStamp = "stamp" };
}
