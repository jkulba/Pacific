namespace Pacific.Core;

/// <summary>The keys that stored password hashes are encrypted with.</summary>
public sealed class PepperKeys
{
    private const int KeySize = 32;

    // The width of the Users.PepperKeyId column.
    private const int MaxKeyIdLength = 64;

    private readonly Dictionary<string, byte[]> _keys;

    private PepperKeys(string currentKeyId, Dictionary<string, byte[]> keys)
    {
        CurrentKeyId = currentKeyId;
        _keys = keys;
    }

    /// <summary>The key that new hashes are encrypted with.</summary>
    public string CurrentKeyId { get; }

    public byte[] Current => _keys[CurrentKeyId];

    /// <summary>
    /// Reads the keys as configured, and throws <see cref="InvalidOperationException"/> if the
    /// current key is missing or any key is malformed.
    /// </summary>
    public static PepperKeys Parse(string? currentKeyId, IReadOnlyDictionary<string, string?> base64Keys)
    {
        if (string.IsNullOrWhiteSpace(currentKeyId))
        {
            throw new InvalidOperationException("Auth__Pepper__CurrentKeyId is not set.");
        }

        var keys = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, value) in base64Keys)
        {
            keys.Add(id, Decode(id, value));
        }

        return keys.ContainsKey(currentKeyId)
            ? new PepperKeys(currentKeyId, keys)
            : throw new InvalidOperationException(
                $"Auth__Pepper__Keys__{currentKeyId}, the current pepper key, is not set.");
    }

    public bool TryGet(string keyId, out byte[] key) => _keys.TryGetValue(keyId, out key!);

    private static byte[] Decode(string id, string? value)
    {
        if (id.Length > MaxKeyIdLength)
        {
            throw new InvalidOperationException($"Pepper key id '{id}' is longer than {MaxKeyIdLength} characters.");
        }

        var key = new byte[KeySize];
        // The value is a secret, so it stays out of the message.
        return Convert.TryFromBase64String(value ?? "", key, out var length) && length == KeySize
            ? key
            : throw new InvalidOperationException(
                $"Auth__Pepper__Keys__{id} must be {KeySize} bytes, base64 encoded.");
    }
}
