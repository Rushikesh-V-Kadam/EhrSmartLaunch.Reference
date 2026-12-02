using System.Text.Json.Serialization;

namespace EhrSmartLaunch.Reference.Models.Api;

/// <summary>
/// A1 answer in the client data-API format: { "SmartLaunchDetail": {...} or null, "TOKEN_EXPIRED": "", "ERROR_MESSAGE": "" }.
/// Only A1 uses this format; S1-S4 use the standard OAuth 2.0 / SMART formats.
/// </summary>
public class SmartLaunchCreateResponse
{
    /// <summary>The new launch, or null on an error (always written, also when null).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public SmartLaunchCreated? SmartLaunchDetail { get; set; }

    /// <summary>Empty on success.</summary>
    [JsonPropertyName("TOKEN_EXPIRED")]
    public string TokenExpired { get; set; } = string.Empty;

    /// <summary>Empty on success; the reason otherwise.</summary>
    [JsonPropertyName("ERROR_MESSAGE")]
    public string ErrorMessage { get; set; } = string.Empty;

    /// <summary>A successful answer.</summary>
    public static SmartLaunchCreateResponse Success(SmartLaunchCreated detail)
    {
        SmartLaunchCreateResponse response = new SmartLaunchCreateResponse();
        response.SmartLaunchDetail = detail;
        return response;
    }

    /// <summary>A failed answer: SmartLaunchDetail = null and the reason in ERROR_MESSAGE.</summary>
    public static SmartLaunchCreateResponse Failure(string message)
    {
        SmartLaunchCreateResponse response = new SmartLaunchCreateResponse();
        response.ErrorMessage = message;
        return response;
    }
}
