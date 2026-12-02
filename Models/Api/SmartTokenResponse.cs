using System.Text.Json.Serialization;

namespace EhrSmartLaunch.Reference.Models.Api;

/// <summary>
/// S3 token answer (OAuth 2.0 + SMART App Launch launch context). Property names are fixed by the standards.
/// Optional values are left out of the JSON when empty.
/// </summary>
public class SmartTokenResponse
{
    /// <summary>The access token: a JWT signed with RS256.</summary>
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>Always "Bearer".</summary>
    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = "Bearer";

    /// <summary>Lifetime of the access token in seconds.</summary>
    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    /// <summary>Granted scopes, space separated.</summary>
    [JsonPropertyName("scope")]
    public string Scope { get; set; } = string.Empty;

    /// <summary>Only when "openid" was granted.</summary>
    [JsonPropertyName("id_token")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? IdToken { get; set; }

    /// <summary>Launch PATIENT_ID.</summary>
    [JsonPropertyName("patient")]
    public string Patient { get; set; } = string.Empty;

    /// <summary>Launch ENCOUNTER_ID, left out when empty.</summary>
    [JsonPropertyName("encounter")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Encounter { get; set; }

    /// <summary>One reference per order ({OrderType}/{OrderID}), then Coverage/{CoverageID}.</summary>
    [JsonPropertyName("fhirContext")]
    public List<FhirContextItem> FhirContext { get; set; } = new List<FhirContextItem>();

    /// <summary>The payer's appContext from the CRD card, unchanged; left out when empty.</summary>
    [JsonPropertyName("appContext")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? AppContext { get; set; }

    /// <summary>Always true: the app runs in its own window without the EHR patient banner.</summary>
    [JsonPropertyName("need_patient_banner")]
    public bool NeedPatientBanner { get; set; } = true;
}

/// <summary>One fhirContext entry: { "reference": "ServiceRequest/ord-1" }.</summary>
public class FhirContextItem
{
    /// <summary>Relative FHIR reference, e.g. ServiceRequest/ord-2-home-pd or Coverage/cov-2.</summary>
    [JsonPropertyName("reference")]
    public string Reference { get; set; } = string.Empty;
}
