using Microsoft.Extensions.Options;
using EhrSmartLaunch.Reference.Configuration;
using EhrSmartLaunch.Reference.Data;
using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Services;

/// <summary>Result of the S1 checks.</summary>
public class AuthorizeCheckResult
{
    /// <summary>
    /// true = client_id or redirect_uri is wrong: show an error page and NEVER redirect
    /// (the redirect URI cannot be trusted).
    /// </summary>
    public bool ShowErrorPage { get; set; }

    /// <summary>OAuth error code to send back to the app (redirect), or null when everything is valid.</summary>
    public string? Error { get; set; }

    /// <summary>Reason (for the error page or error_description).</summary>
    public string? ErrorDescription { get; set; }

    /// <summary>The checked request, when valid.</summary>
    public PendingAuthorization? Pending { get; set; }
}

/// <summary>
/// S1 checks (client, redirect URI, response type, aud, PKCE, launch, scopes) and S2 code creation.
/// </summary>
public class AuthorizeService
{
    private readonly ISmartClientRepository _clients;
    private readonly ISmartLaunchRepository _launches;
    private readonly ISmartAuthCodeRepository _codes;
    private readonly SmartSettings _settings;

    /// <summary>Created by dependency injection.</summary>
    public AuthorizeService(ISmartClientRepository clients, ISmartLaunchRepository launches, ISmartAuthCodeRepository codes,
        IOptions<SmartSettings> settings)
    {
        _clients = clients;
        _launches = launches;
        _codes = codes;
        _settings = settings.Value;
    }

    /// <summary>S1: runs every check in the order the specification describes.</summary>
    public async Task<AuthorizeCheckResult> CheckAsync(string? responseType, string? clientId, string? redirectUri,
        string? launch, string? scope, string? state, string? aud, string? codeChallenge, string? codeChallengeMethod,
        CancellationToken cancellationToken)
    {
        AuthorizeCheckResult result = new AuthorizeCheckResult();

        // 1. client_id and redirect_uri: on failure show an error page (no redirect).
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(redirectUri))
        {
            return ErrorPage(result, "client_id and redirect_uri are required.");
        }
        SmartClientRow? client = await _clients.FindAsync(clientId, cancellationToken);
        if (client == null || !client.Enabled)
        {
            return ErrorPage(result, "Unknown or disabled client_id.");
        }
        if (!client.RedirectUris.Contains(redirectUri))
        {
            return ErrorPage(result, "redirect_uri is not registered for this client (exact match required).");
        }

        // 2. All other errors are returned to the app's redirect URI.
        if (responseType != "code")
        {
            return Redirect(result, "unsupported_response_type", "response_type must be code.");
        }
        if (string.IsNullOrWhiteSpace(state))
        {
            return Redirect(result, "invalid_request", "state is required.");
        }
        if (string.IsNullOrWhiteSpace(aud) || aud.TrimEnd('/') != _settings.FhirBase)
        {
            return Redirect(result, "invalid_request", "aud must be the FHIR server base URL.");
        }
        if (string.IsNullOrWhiteSpace(codeChallenge) || codeChallengeMethod != "S256")
        {
            return Redirect(result, "invalid_request", "PKCE with code_challenge_method S256 is required.");
        }
        if (string.IsNullOrWhiteSpace(launch))
        {
            return Redirect(result, "invalid_request", "launch is required (EHR launch).");
        }

        DateTime nowUtc = DateTime.UtcNow;
        SmartLaunchRow? launchRow = await _launches.FindValidAsync(launch, nowUtc, cancellationToken);
        if (launchRow == null)
        {
            return Redirect(result, "invalid_request", "launch expired or unknown.");
        }
        if (client.InsurancePlanId.HasValue && client.InsurancePlanId.Value != launchRow.InsurancePlanId)
        {
            // One payer's app must never open another payer's launch.
            return Redirect(result, "invalid_request", "launch expired or unknown.");
        }

        string? grantedScope = GrantScopes(scope, client.AllowedScopes);
        if (grantedScope == null)
        {
            return Redirect(result, "invalid_scope", "scope must contain launch and at least one allowed scope.");
        }

        await _launches.MarkFirstUsedAsync(launchRow.LaunchId, nowUtc, cancellationToken);

        PendingAuthorization pending = new PendingAuthorization();
        pending.ClientId = client.ClientId;
        pending.RedirectUri = redirectUri;
        pending.State = state;
        pending.Scope = grantedScope;
        pending.CodeChallenge = codeChallenge;
        pending.LaunchId = launchRow.LaunchId;
        pending.LaunchPractitionerId = launchRow.UserPractitionerId;
        result.Pending = pending;
        return result;
    }

    /// <summary>S2: creates the one-time code for the signed-in user and saves its hash. Returns the code.</summary>
    public async Task<string> CreateCodeAsync(PendingAuthorization pending, string userId, string? practitionerId,
        CancellationToken cancellationToken)
    {
        string code = SmartCrypto.NewAuthorizationCode();

        SmartAuthCodeRow row = new SmartAuthCodeRow();
        row.CodeHash = SmartCrypto.Sha256Base64Url(code);
        row.ClientId = pending.ClientId;
        row.RedirectUri = pending.RedirectUri;
        row.Scope = pending.Scope;
        row.CodeChallenge = pending.CodeChallenge;
        row.LaunchId = pending.LaunchId;
        row.UserId = userId;
        row.PractitionerId = practitionerId;
        row.ExpiresAt = DateTime.UtcNow.AddSeconds(_settings.AuthCodeLifetimeSeconds);
        await _codes.InsertAsync(row, cancellationToken);
        return code;
    }

    /// <summary>{redirect_uri}?code=...&amp;state=... or ?error=...&amp;state=...</summary>
    public static string BuildRedirect(string redirectUri, Dictionary<string, string?> values)
    {
        string url = redirectUri;
        string separator = redirectUri.Contains('?') ? "&" : "?";
        foreach (KeyValuePair<string, string?> pair in values)
        {
            if (pair.Value == null)
            {
                continue;
            }
            url = url + separator + pair.Key + "=" + Uri.EscapeDataString(pair.Value);
            separator = "&";
        }
        return url;
    }

    /// <summary>
    /// The requested scopes that are supported and allowed for the client, space separated;
    /// null when "launch" is missing or nothing else is left.
    /// </summary>
    private string? GrantScopes(string? requested, string? allowedForClient)
    {
        if (string.IsNullOrWhiteSpace(requested))
        {
            return null;
        }
        string[] requestedScopes = requested.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        HashSet<string>? allowed = null;
        if (!string.IsNullOrWhiteSpace(allowedForClient))
        {
            allowed = new HashSet<string>(allowedForClient.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        }

        List<string> granted = new List<string>();
        bool hasLaunch = false;
        foreach (string item in requestedScopes)
        {
            if (!_settings.SupportedScopes.Contains(item))
            {
                continue;
            }
            if (allowed != null && !allowed.Contains(item))
            {
                continue;
            }
            if (!granted.Contains(item))
            {
                granted.Add(item);
            }
            if (item == "launch")
            {
                hasLaunch = true;
            }
        }
        if (!hasLaunch || granted.Count < 2)
        {
            return null;
        }
        return string.Join(' ', granted);
    }

    private static AuthorizeCheckResult ErrorPage(AuthorizeCheckResult result, string description)
    {
        result.ShowErrorPage = true;
        result.Error = "invalid_request";
        result.ErrorDescription = description;
        return result;
    }

    private static AuthorizeCheckResult Redirect(AuthorizeCheckResult result, string error, string description)
    {
        result.Error = error;
        result.ErrorDescription = description;
        return result;
    }
}
