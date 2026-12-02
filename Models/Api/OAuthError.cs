using System.Text.Json.Serialization;

namespace EhrSmartLaunch.Reference.Models.Api;

/// <summary>
/// Standard OAuth 2.0 error answer of S3: { "error": "invalid_grant", "error_description": "..." }.
/// </summary>
public class OAuthError
{
    /// <summary>OAuth error code: invalid_request, invalid_client, invalid_grant, unsupported_grant_type, invalid_scope, server_error.</summary>
    [JsonPropertyName("error")]
    public string Error { get; set; } = string.Empty;

    /// <summary>Human-readable reason (never contains secrets or patient data).</summary>
    [JsonPropertyName("error_description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorDescription { get; set; }

    /// <summary>Creates an error answer.</summary>
    public static OAuthError Create(string error, string? description)
    {
        OAuthError result = new OAuthError();
        result.Error = error;
        result.ErrorDescription = description;
        return result;
    }
}
