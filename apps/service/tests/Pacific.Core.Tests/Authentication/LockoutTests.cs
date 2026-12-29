using Pacific.Core.Authentication;

namespace Pacific.Core.Tests.Authentication;

public class LockoutTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(4, 0)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(7, 4)]
    [InlineData(8, 8)]
    [InlineData(9, 15)]
    [InlineData(99, 15)]
    public void The_lock_doubles_from_the_fifth_failure_up_to_fifteen_minutes(int failures, int minutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(minutes), Lockout.DurationAfter(failures));
    }
}
