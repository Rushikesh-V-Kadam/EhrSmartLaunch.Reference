namespace EhrSmartLaunch.Reference.Models.Api;

/// <summary>
/// The checked S1 authorize request, kept in the server-side session while the clinician signs in at the IdP.
/// S2 reads it back to create the authorization code.
/// </summary>
public class PendingAuthorization
{
    /// <summary>The payer app (PA_SMART_CLIENT.CLIENT_ID).</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>The registered redirect URI the app sent.</summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>The app's state value, returned unchanged.</summary>
    public string State { get; set; } = string.Empty;

    /// <summary>Granted scopes, space separated.</summary>
    public string Scope { get; set; } = string.Empty;

    /// <summary>PKCE S256 code_challenge.</summary>
    public string CodeChallenge { get; set; } = string.Empty;

    /// <summary>The launch (PA_SMART_LAUNCH.LAUNCH_ID).</summary>
    public string LaunchId { get; set; } = string.Empty;

    /// <summary>USER_PRACTITIONER_ID of the launch (for the same-practitioner check), or null.</summary>
    public string? LaunchPractitionerId { get; set; }
}
