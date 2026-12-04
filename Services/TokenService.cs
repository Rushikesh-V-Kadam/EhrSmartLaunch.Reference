using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using EhrSmartLaunch.Reference.Configuration;
using EhrSmartLaunch.Reference.Data;
using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Services;

/// <summary>Result of S3: either a token answer, or an OAuth error with its HTTP status.</summary>
public class TokenResult
{
    /// <summary>The token answer when the request was valid.</summary>
    public SmartTokenResponse? Token { get; set; }

    /// <summary>The OAuth error otherwise.</summary>
    public OAuthError? Error { get; set; }

    /// <summary>HTTP status for the error: 400, or 401 for invalid_client.</summary>
    public int StatusCode { get; set; } = 200;
}

/// <summary>
/// S3: checks the token request (client, one-time code, redirect URI, PKCE) and issues the access token,
/// the id_token and the SMART launch context.
/// </summary>
public class TokenService
{
    private readonly ISmartClientRepository _clients;
    private readonly ISmartAuthCodeRepository _codes;
    private readonly ISmartLaunchRepository _launches;
    private readonly TokenSigningService _signing;
    private readonly SmartSettings _settings;
    private readonly ILogger<TokenService> _logger;

    /// <summary>Created by dependency injection.</summary>
    public TokenService(ISmartClientRepository clients, ISmartAuthCodeRepository codes, ISmartLaunchRepository launches,
        TokenSigningService signing, IOptions<SmartSettings> settings, ILogger<TokenService> logger)
    {
        _clients = clients;
        _codes = codes;
        _launches = launches;
        _signing = signing;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Runs the S3 checks. basicClientId / basicSecret come from the Authorization: Basic header (confidential apps);
    /// formClientId from the form (public apps).
    /// </summary>
    public async Task<TokenResult> IssueAsync(string? grantType, string? code, string? redirectUri, string? codeVerifier,
        string? formClientId, string? basicClientId, string? basicSecret, CancellationToken cancellationToken)
    {
        if (grantType != "authorization_code")
        {
            return Fail("unsupported_grant_type", "grant_type must be authorization_code.", 400);
        }
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(redirectUri) || string.IsNullOrWhiteSpace(codeVerifier))
        {
            return Fail("invalid_request", "code, redirect_uri and code_verifier are required.", 400);
        }

        // 1. The client: HTTP Basic for confidential apps, client_id in the form for public apps.
        string? clientId = string.IsNullOrWhiteSpace(basicClientId) ? formClientId : basicClientId;
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return Fail("invalid_client", "Client authentication is required.", 401);
        }
        SmartClientRow? client = await _clients.FindAsync(clientId, cancellationToken);
        if (client == null || !client.Enabled)
        {
            return Fail("invalid_client", "Unknown or disabled client.", 401);
        }
        if (client.IsConfidential)
        {
            if (string.IsNullOrEmpty(basicSecret) || !SmartCrypto.SecretMatches(basicSecret, client.ClientSecretHash))
            {
                return Fail("invalid_client", "Client authentication failed.", 401);
            }
        }

        // 2. The code: read AND delete in one statement, so it works only once.
        SmartAuthCodeRow? codeRow = await _codes.TakeAsync(SmartCrypto.Sha256Base64Url(code), cancellationToken);
        if (codeRow == null)
        {
            return Fail("invalid_grant", "The code is unknown or was already used.", 400);
        }
        if (codeRow.ExpiresAt <= DateTime.UtcNow)
        {
            return Fail("invalid_grant", "The code is expired.", 400);
        }
        if (codeRow.ClientId != client.ClientId || codeRow.RedirectUri != redirectUri)
        {
            return Fail("invalid_grant", "The code was issued to another client or redirect_uri.", 400);
        }

        // 3. PKCE S256.
        if (!SmartCrypto.PkceMatches(codeVerifier, codeRow.CodeChallenge))
        {
            return Fail("invalid_grant", "code_verifier does not match the code_challenge.", 400);
        }

        // 4. The launch context.
        SmartLaunchRow? launch = await _launches.FindAsync(codeRow.LaunchId, cancellationToken);
        if (launch == null)
        {
            return Fail("invalid_grant", "The launch of this code no longer exists.", 400);
        }

        SmartTokenResponse token = BuildToken(client, codeRow, launch);
        _logger.LogInformation("SMART token issued: client {ClientId}, launch {LaunchId}, user {UserId}.",
            client.ClientId, launch.LaunchId, codeRow.UserId);
        TokenResult result = new TokenResult();
        result.Token = token;
        return result;
    }

    private SmartTokenResponse BuildToken(SmartClientRow client, SmartAuthCodeRow codeRow, SmartLaunchRow launch)
    {
        DateTime nowUtc = DateTime.UtcNow;
        DateTime expiresUtc = nowUtc.AddMinutes(_settings.AccessTokenLifetimeMinutes);
        string? fhirUser = null;
        if (!string.IsNullOrWhiteSpace(codeRow.PractitionerId))
        {
            fhirUser = _settings.FhirBase + "/Practitioner/" + codeRow.PractitionerId;
        }

        // Access token: read by the FHIR API (aud = FHIR base URL), checked with the S4 public key.
        Dictionary<string, object> accessClaims = new Dictionary<string, object>();
        accessClaims["sub"] = codeRow.UserId;
        accessClaims["client_id"] = client.ClientId;
        accessClaims["scope"] = codeRow.Scope;
        accessClaims["patient"] = launch.PatientId;
        accessClaims["jti"] = SmartCrypto.NewTokenId();
        if (fhirUser != null)
        {
            accessClaims["fhirUser"] = fhirUser;
        }
        SecurityTokenDescriptor access = new SecurityTokenDescriptor();
        access.Issuer = _settings.Issuer;
        access.Audience = _settings.FhirBase;
        access.IssuedAt = nowUtc;
        access.NotBefore = nowUtc;
        access.Expires = expiresUtc;
        access.Claims = accessClaims;

        SmartTokenResponse token = new SmartTokenResponse();
        token.AccessToken = _signing.CreateJwt(access);
        token.ExpiresIn = _settings.AccessTokenLifetimeMinutes * 60;
        token.Scope = codeRow.Scope;
        token.Patient = launch.PatientId;
        token.Encounter = launch.EncounterId;
        token.AppContext = launch.AppContext;
        token.NeedPatientBanner = true;

        // fhirContext: one reference per order, then the coverage.
        foreach (LaunchOrder order in launch.Orders)
        {
            FhirContextItem item = new FhirContextItem();
            item.Reference = order.OrderType + "/" + order.OrderID;
            token.FhirContext.Add(item);
        }
        if (!string.IsNullOrWhiteSpace(launch.CoverageId))
        {
            FhirContextItem coverage = new FhirContextItem();
            coverage.Reference = "Coverage/" + launch.CoverageId;
            token.FhirContext.Add(coverage);
        }

        // id_token only when openid was granted (aud = the app's client_id).
        List<string> scopes = new List<string>(codeRow.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (scopes.Contains("openid"))
        {
            Dictionary<string, object> idClaims = new Dictionary<string, object>();
            idClaims["sub"] = codeRow.UserId;
            if (fhirUser != null && scopes.Contains("fhirUser"))
            {
                idClaims["fhirUser"] = fhirUser;
            }
            SecurityTokenDescriptor id = new SecurityTokenDescriptor();
            id.Issuer = _settings.Issuer;
            id.Audience = client.ClientId;
            id.IssuedAt = nowUtc;
            id.NotBefore = nowUtc;
            id.Expires = expiresUtc;
            id.Claims = idClaims;
            token.IdToken = _signing.CreateJwt(id);
        }
        return token;
    }

    private static TokenResult Fail(string error, string description, int statusCode)
    {
        TokenResult result = new TokenResult();
        result.Error = OAuthError.Create(error, description);
        result.StatusCode = statusCode;
        return result;
    }
}
