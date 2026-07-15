using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// Generates and hashes the high-entropy tokens behind magic links and refresh tokens (§7.3).
/// Only the hash is ever persisted; the raw value lives only in the emailed link / BFF cookie.
/// SHA-256 (not bcrypt/argon) is correct here: the input is a 256-bit random value, so there is
/// no low-entropy secret to slow down brute-forcing — a plain fast hash is sufficient and lets us
/// look tokens up by an indexed column.
/// </summary>
public static class TokenHasher
{
    /// <summary>A URL-safe, 256-bit cryptographically-random token.</summary>
    public static string NewRawToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Base64Url.EncodeToString(bytes);
    }

    /// <summary>Lowercase-hex SHA-256 of the raw token (64 chars — within the 128-char column).</summary>
    public static string Hash(string rawToken)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexStringLower(digest);
    }
}
