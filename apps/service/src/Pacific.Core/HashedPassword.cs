namespace Pacific.Core;

/// <summary>
/// What is stored for a password, in <see cref="User.PasswordHash"/> and <see cref="User.PepperKeyId"/>.
/// </summary>
public sealed record HashedPassword(byte[] PasswordHash, string PepperKeyId);
