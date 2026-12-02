namespace EhrSmartLaunch.Reference.Configuration;

/// <summary>
/// Settings of the SMART launch and SMART authorization server (appsettings section "Smart").
/// </summary>
public class SmartSettings
{
    /// <summary>Name of the appsettings section.</summary>
    public const string SectionName = "Smart";

    /// <summary>
    /// Base URL of the provider FHIR API, e.g. https://fhir.provider.example/FHIRAPI/fhir/r4.
    /// Sent to the payer app as "iss", required as "aud" at S1, and used in fhirUser.
    /// Must be exactly the FHIR API's public base URL.
    /// </summary>
    public string FhirBaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// "iss" of the tokens this application signs, e.g. https://ehr.example.com/smart.
    /// Must be the same value as the FHIR API setting SmartConfiguration:Issuer.
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>How long a launch (PA_SMART_LAUNCH row) can be used after A1. Default 15 minutes.</summary>
    public int LaunchLifetimeMinutes { get; set; } = 15;

    /// <summary>How long an authorization code (PA_SMART_AUTH_CODE row) lives. Default 120 seconds.</summary>
    public int AuthCodeLifetimeSeconds { get; set; } = 120;

    /// <summary>Lifetime of the access token and id_token. Default 60 minutes.</summary>
    public int AccessTokenLifetimeMinutes { get; set; } = 60;

    /// <summary>
    /// Path of the RSA private key (PEM) that signs the tokens. Keep the file in a protected key store.
    /// Empty = a temporary key is created at start-up (tokens stop working after a restart): for local tests only.
    /// </summary>
    public string SigningKeyPemFile { get; set; } = string.Empty;

    /// <summary>"kid" of the signing key, published at S4 (/smart/jwks).</summary>
    public string SigningKeyId { get; set; } = "ehr-smart-1";

    /// <summary>
    /// true = the clinician who signs in must be the launch's USER_PRACTITIONER_ID (recommended).
    /// The check is skipped when the launch has no practitioner.
    /// </summary>
    public bool RequireSamePractitioner { get; set; } = true;

    /// <summary>Scopes this server grants (exact strings). Must match the FHIR API's ScopesSupported setting.</summary>
    public List<string> SupportedScopes { get; set; } = new List<string>();

    /// <summary>FHIR base URL without a trailing slash.</summary>
    public string FhirBase
    {
        get { return FhirBaseUrl.TrimEnd('/'); }
    }
}
