using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using EhrSmartLaunch.Reference.Configuration;

namespace EhrSmartLaunch.Reference.Services;

/// <summary>
/// Holds the RSA key that signs the access tokens and id_tokens (RS256), and publishes its public part (S4 JWKS).
/// Registered as a singleton.
/// </summary>
public class TokenSigningService : IDisposable
{
    private readonly RSA _rsa;
    private readonly SigningCredentials _credentials;
    private readonly string _keyId;
    private readonly JsonWebTokenHandler _handler = new JsonWebTokenHandler();

    /// <summary>Loads the key from Smart:SigningKeyPemFile, or creates a temporary key when it is empty.</summary>
    public TokenSigningService(IOptions<SmartSettings> settings, ILogger<TokenSigningService> logger)
    {
        SmartSettings smart = settings.Value;
        _keyId = smart.SigningKeyId;

        if (string.IsNullOrWhiteSpace(smart.SigningKeyPemFile))
        {
            // Local tests only: tokens signed with this key stop working after a restart.
            _rsa = RSA.Create(2048);
            logger.LogWarning("Smart:SigningKeyPemFile is empty - using a temporary signing key. Do not use this in production.");
        }
        else
        {
            // PEM with "-----BEGIN PRIVATE KEY-----" (PKCS#8) or "-----BEGIN RSA PRIVATE KEY-----" (PKCS#1).
            _rsa = RSA.Create();
            string pem = File.ReadAllText(smart.SigningKeyPemFile);
            _rsa.ImportFromPem(pem);
        }

        RsaSecurityKey key = new RsaSecurityKey(_rsa);
        key.KeyId = _keyId;
        _credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);
    }

    /// <summary>Signs a JWT with the given claims (iss, aud, exp ... are passed in the descriptor).</summary>
    public string CreateJwt(SecurityTokenDescriptor descriptor)
    {
        descriptor.SigningCredentials = _credentials;
        return _handler.CreateToken(descriptor);
    }

    /// <summary>The JSON Web Key Set with the public key only (S4).</summary>
    public Dictionary<string, object> GetJwks()
    {
        RSAParameters publicKey = _rsa.ExportParameters(false);
        Dictionary<string, object> jwk = new Dictionary<string, object>();
        jwk["kty"] = "RSA";
        jwk["use"] = "sig";
        jwk["alg"] = "RS256";
        jwk["kid"] = _keyId;
        jwk["n"] = SmartCrypto.Base64Url(publicKey.Modulus ?? Array.Empty<byte>());
        jwk["e"] = SmartCrypto.Base64Url(publicKey.Exponent ?? Array.Empty<byte>());

        List<object> keys = new List<object>();
        keys.Add(jwk);
        // When you change keys: add the old public key here too, until the tokens signed with it have expired.

        Dictionary<string, object> jwks = new Dictionary<string, object>();
        jwks["keys"] = keys;
        return jwks;
    }

    /// <summary>Releases the key.</summary>
    public void Dispose()
    {
        _rsa.Dispose();
    }
}
