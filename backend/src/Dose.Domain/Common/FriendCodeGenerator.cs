using System.Security.Cryptography;
using System.Text;

namespace Dose.Domain.Common;

/// <summary>
/// Generates and normalizes unpredictable Crockford Base32 friend and invite codes.
/// </summary>
public static class FriendCodeGenerator
{
    private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    public const int RawLength = 10;

    /// <summary>
    /// Generates a cryptographically random 10-character Crockford Base32 code formatted as XXXX-XXXX-XX.
    /// </summary>
    public static string Generate()
    {
        Span<char> raw = stackalloc char[RawLength];
        for (int i = 0; i < RawLength; i++)
        {
            raw[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return $"{raw[..4]}-{raw.Slice(4, 4)}-{raw.Slice(8, 2)}";
    }

    /// <summary>
    /// Normalizes a user-supplied code into canonical XXXX-XXXX-XX format, or returns null if invalid.
    /// </summary>
    public static string? NormalizeAndFormat(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var sb = new StringBuilder(RawLength);
        foreach (char ch in input.Trim().ToUpperInvariant())
        {
            if (ch is '-' or ' ')
                continue;

            char mapped = ch switch
            {
                'I' or 'L' => '1',
                'O' => '0',
                _ => ch
            };

            if (!Alphabet.Contains(mapped))
                return null;

            sb.Append(mapped);
            if (sb.Length > RawLength)
                return null;
        }

        if (sb.Length != RawLength)
            return null;

        string raw = sb.ToString();
        return $"{raw[..4]}-{raw.Substring(4, 4)}-{raw.Substring(8, 2)}";
    }
}
