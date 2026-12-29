using System.Security.Cryptography;
using Pacific.Core.Passwords;

namespace Pacific.Core.Accounts;

/// <summary>Adds users, and their customers, for an operator.</summary>
public class UserProvisioning(IUserRepository repository, PepperedPasswordHasher hasher)
{
    /// <summary>
    /// Adds the user to the customer of that name, adding the customer first if there is none.
    /// Returns why the user was refused, in which case nothing is added, or null on success.
    /// The names must not be blank.
    /// </summary>
    public async Task<string?> CreateUserAsync(
        string customerName, string userName, string password, CancellationToken cancellationToken = default)
    {
        if (PasswordRules.Check(password, userName) is { } violation)
        {
            return Describe(violation);
        }

        if (await repository.FindUserByNameAsync(userName, cancellationToken) is not null)
        {
            return $"The user name '{userName}' is already taken.";
        }

        var customer = await repository.FindCustomerByNameAsync(customerName, cancellationToken);
        if (customer is null)
        {
            customer = new Customer { Name = customerName };
            await repository.AddCustomerAsync(customer, cancellationToken);
        }

        await repository.AddUserAsync(
            new User
            {
                CustomerId = customer.CustomerId,
                UserName = userName,
                Password = hasher.Hash(password),
                SecurityStamp = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            },
            cancellationToken);
        return null;
    }

    private static string Describe(PasswordRuleViolation violation) => violation switch
    {
        PasswordRuleViolation.TooShort => $"The password must be at least {PasswordRules.MinLength} characters.",
        PasswordRuleViolation.TooLong => $"The password must be at most {PasswordRules.MaxLength} characters.",
        PasswordRuleViolation.Blocklisted => "The password is too common.",
        PasswordRuleViolation.ContainsUserName => "The password must not contain the user name.",
        PasswordRuleViolation.InvalidCharacters => "The password has characters that are not valid Unicode.",
        _ => throw new ArgumentOutOfRangeException(nameof(violation), violation, null),
    };
}
