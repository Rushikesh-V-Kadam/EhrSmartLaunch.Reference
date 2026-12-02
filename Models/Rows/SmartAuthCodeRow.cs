namespace EhrSmartLaunch.Reference.Models.Rows;

/// <summary>
/// One row of PA_SMART_AUTH_CODE: a one-time authorization code (written by S2, read and deleted by S3).
/// The code itself is never stored, only its hash.
/// </summary>
public class SmartAuthCodeRow
{
    /// <summary>CODE_HASH VARCHAR2(64): base64url(SHA-256(code)).</summary>
    public string CodeHash { get; set; } = string.Empty;

    /// <summary>CLIENT_ID VARCHAR2(100): the app the code was issued to.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>REDIRECT_URI VARCHAR2(2000): must be sent again, unchanged, at S3.</summary>
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>SCOPE VARCHAR2(2000): granted scopes, space separated.</summary>
    public string Scope { get; set; } = string.Empty;

    /// <summary>CODE_CHALLENGE VARCHAR2(128): PKCE S256 challenge from S1.</summary>
    public string CodeChallenge { get; set; } = string.Empty;

    /// <summary>LAUNCH_ID VARCHAR2(64): = PA_SMART_LAUNCH.LAUNCH_ID.</summary>
    public string LaunchId { get; set; } = string.Empty;

    /// <summary>USER_ID VARCHAR2(200): signed-in user (IdP subject), becomes "sub".</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>PRACTITIONER_ID VARCHAR2(64): EHR practitioner of the user, becomes fhirUser.</summary>
    public string? PractitionerId { get; set; }

    /// <summary>EXPIRES_AT TIMESTAMP (UTC).</summary>
    public DateTime ExpiresAt { get; set; }
}
