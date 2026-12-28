namespace Pacific.Core;

/// <summary>
/// What is stored for a password. See <see cref="User.Password"/>.
/// </summary>
public sealed record HashedPassword(byte[] PasswordHash, string PepperKeyId);
