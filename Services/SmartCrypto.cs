using System.Security.Cryptography;
using System.Text;

namespace EhrSmartLaunch.Reference.Services;

/// <summary>
/// Random values and hashes used by the launch and the authorization server.
/// Never use Random, Guid or a database sequence for these values: they must not be guessable.
/// </summary>
public static class SmartCrypto
{
    /// <summary>LaunchID: 16 random bytes as 32 lowercase hex characters.</summary>
    public static string NewLaunchId()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>Authorization code: 32 random bytes, base64url (43 characters).</summary>
    public static string NewAuthorizationCode()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(32);
        return Base64Url(bytes);
    }

    /// <summary>Token id (jti): 16 random bytes as hex.</summary>
    public static string NewTokenId()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(16);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>base64url(SHA-256(UTF-8 text)): used for CODE_HASH, CLIENT_SECRET_HASH and the PKCE S256 check.</summary>
    public static string Sha256Base64Url(string text)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Base64Url(hash);
    }

    /// <summary>
    /// PKCE S256: base64url(SHA-256(ASCII(code_verifier))) must equal the code_challenge sent at S1.
    /// Compared in fixed time.
    /// </summary>
    public static bool PkceMatches(string codeVerifier, string codeChallenge)
    {
        byte[] hash = SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier));
        string computed = Base64Url(hash);
        return FixedTimeEquals(computed, codeChallenge);
    }

    /// <summary>Compares a client secret with CLIENT_SECRET_HASH in fixed time.</summary>
    public static bool SecretMatches(string secret, string? storedHash)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            return false;
        }
        return FixedTimeEquals(Sha256Base64Url(secret), storedHash);
    }

    /// <summary>Base64url without padding (RFC 7515).</summary>
    public static string Base64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        byte[] a = Encoding.ASCII.GetBytes(left);
        byte[] b = Encoding.ASCII.GetBytes(right);
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
