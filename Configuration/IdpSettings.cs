namespace EhrSmartLaunch.Reference.Configuration;

/// <summary>
/// The client's identity provider (any OpenID Connect IdP: Azure Entra ID, Okta, Keycloak ...).
/// Used only to sign the clinician in (appsettings section "Idp"). Changing the IdP = changing these values.
/// </summary>
public class IdpSettings
{
    /// <summary>Name of the appsettings section.</summary>
    public const string SectionName = "Idp";

    /// <summary>OpenID Connect authority (issuer) of the IdP, e.g. https://login.microsoftonline.com/{tenant}/v2.0.</summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>Client id of the EHR application's registration at the IdP (not a payer app).</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Client secret of that registration. SENSITIVE: keep it in the encrypted settings file.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Redirect URI path registered at the IdP, handled by the ASP.NET Core OpenID Connect middleware.
    /// After a successful sign-in the middleware forwards the browser to S2 (/smart/idp-callback).
    /// Register https://{ehr}{CallbackPath} at the IdP.
    /// </summary>
    public string CallbackPath { get; set; } = "/smart/idp-signin";

    /// <summary>
    /// Name of the IdP claim that holds the EHR practitioner id of the signed-in user.
    /// TODO (EHR team): if the IdP has no such claim, replace ClaimPractitionerLookup with a lookup in the EHR user table.
    /// </summary>
    public string PractitionerIdClaim { get; set; } = "practitioner_id";
}
