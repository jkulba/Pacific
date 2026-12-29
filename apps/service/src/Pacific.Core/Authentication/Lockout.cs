namespace Pacific.Core.Authentication;

/// <summary>How failed sign-ins slow down guessing at one account.</summary>
public static class Lockout
{
    /// <summary>The count of consecutive failures that first locks an account.</summary>
    public const int FirstAt = 5;

    /// <summary>The count of consecutive failures that disables an account.</summary>
    public const int DisableAt = 100;

    private static readonly TimeSpan Longest = TimeSpan.FromMinutes(15);

    /// <summary>One minute at the fifth failure, doubling with each one after it.</summary>
    public static TimeSpan DurationAfter(int failures)
    {
        if (failures < FirstAt)
        {
            return TimeSpan.Zero;
        }

        // Past four doublings it is longer than the longest, so don't keep shifting.
        var duration = TimeSpan.FromMinutes(1 << Math.Min(failures - FirstAt, 4));
        return duration < Longest ? duration : Longest;
    }
}
