namespace Pacific.Core.Passwords;

/// <summary>
/// What is stored for a password. See <see cref="Accounts.User.Password"/>.
/// </summary>
public sealed record HashedPassword(byte[] PasswordHash, string PepperKeyId);
