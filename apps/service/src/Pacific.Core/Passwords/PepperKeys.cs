namespace Pacific.Core.Passwords;

/// <summary>The keys that stored password hashes are encrypted with.</summary>
public sealed class PepperKeys
{
    /// <summary>The configuration section that holds the two settings below.</summary>
    public const string SectionName = "Auth:Pepper";

    public const string CurrentKeyIdSetting = "CurrentKeyId";

    /// <summary>One entry for each key, named by its id.</summary>
    public const string KeysSetting = "Keys";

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
            throw new InvalidOperationException($"{Variable(CurrentKeyIdSetting)} is not set.");
        }

        var keys = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, value) in base64Keys)
        {
            keys.Add(id, Decode(id, value));
        }

        return keys.ContainsKey(currentKeyId)
            ? new PepperKeys(currentKeyId, keys)
            : throw new InvalidOperationException(
                $"{Variable($"{KeysSetting}:{currentKeyId}")}, the current pepper key, is not set.");
    }

    public bool TryGet(string keyId, out byte[] key) => _keys.TryGetValue(keyId, out key!);

    // Messages name a setting as the environment variable that provides it.
    private static string Variable(string setting) => $"{SectionName}:{setting}".Replace(":", "__");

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
                $"{Variable($"{KeysSetting}:{id}")} must be {KeySize} bytes, base64 encoded.");
    }
}
