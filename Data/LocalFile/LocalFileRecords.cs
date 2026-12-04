using System.Text.Json.Serialization;
using EhrSmartLaunch.Reference.Models.Api;

namespace EhrSmartLaunch.Reference.Data.LocalFile;

// DEMO ONLY: the shape of one row in each local table file. JSON names = the Oracle column names
// (Database/01_smart_tables.sql), so the files read like the tables. Times are UTC ("2026-12-04T10:15:00Z").

/// <summary>One row of LocalData/PA_SMART_CLIENT.json.</summary>
public class SmartClientFileRecord
{
    /// <summary>CLIENT_ID.</summary>
    [JsonPropertyName("CLIENT_ID")]
    public string ClientId { get; set; } = string.Empty;

    /// <summary>INSURANCE_PLAN_ID; null = any launch.</summary>
    [JsonPropertyName("INSURANCE_PLAN_ID")]
    public int? InsurancePlanId { get; set; }

    /// <summary>CLIENT_NAME.</summary>
    [JsonPropertyName("CLIENT_NAME")]
    public string? ClientName { get; set; }

    /// <summary>CLIENT_TYPE: public | confidential.</summary>
    [JsonPropertyName("CLIENT_TYPE")]
    public string ClientType { get; set; } = "public";

    /// <summary>CLIENT_SECRET_HASH: base64url(SHA-256(secret)); confidential apps only.</summary>
    [JsonPropertyName("CLIENT_SECRET_HASH")]
    public string? ClientSecretHash { get; set; }

    /// <summary>REDIRECT_URIS_JSON, kept as a JSON array in the file.</summary>
    [JsonPropertyName("REDIRECT_URIS_JSON")]
    public List<string> RedirectUris { get; set; } = new List<string>();

    /// <summary>ALLOWED_SCOPES, space separated; null = every supported scope.</summary>
    [JsonPropertyName("ALLOWED_SCOPES")]
    public string? AllowedScopes { get; set; }

    /// <summary>ENABLED: 1 = may sign in, 0 = blocked.</summary>
    [JsonPropertyName("ENABLED")]
    public int Enabled { get; set; } = 1;
}

/// <summary>One row of LocalData/PA_SMART_LAUNCH.json.</summary>
public class SmartLaunchFileRecord
{
    /// <summary>LAUNCH_ID.</summary>
    [JsonPropertyName("LAUNCH_ID")]
    public string LaunchId { get; set; } = string.Empty;

    /// <summary>INSURANCE_PLAN_ID.</summary>
    [JsonPropertyName("INSURANCE_PLAN_ID")]
    public int InsurancePlanId { get; set; }

    /// <summary>PATIENT_ID.</summary>
    [JsonPropertyName("PATIENT_ID")]
    public string PatientId { get; set; } = string.Empty;

    /// <summary>ENCOUNTER_ID.</summary>
    [JsonPropertyName("ENCOUNTER_ID")]
    public string? EncounterId { get; set; }

    /// <summary>USER_PRACTITIONER_ID.</summary>
    [JsonPropertyName("USER_PRACTITIONER_ID")]
    public string? UserPractitionerId { get; set; }

    /// <summary>COVERAGE_ID.</summary>
    [JsonPropertyName("COVERAGE_ID")]
    public string? CoverageId { get; set; }

    /// <summary>ORDERS_JSON, kept as a JSON array in the file.</summary>
    [JsonPropertyName("ORDERS_JSON")]
    public List<LaunchOrder> Orders { get; set; } = new List<LaunchOrder>();

    /// <summary>APP_URL.</summary>
    [JsonPropertyName("APP_URL")]
    public string AppUrl { get; set; } = string.Empty;

    /// <summary>APP_CONTEXT, unchanged text.</summary>
    [JsonPropertyName("APP_CONTEXT")]
    public string? AppContext { get; set; }

    /// <summary>CREATED_AT (UTC).</summary>
    [JsonPropertyName("CREATED_AT")]
    public DateTime CreatedAt { get; set; }

    /// <summary>EXPIRES_AT (UTC).</summary>
    [JsonPropertyName("EXPIRES_AT")]
    public DateTime ExpiresAt { get; set; }

    /// <summary>FIRST_USED_AT (UTC).</summary>
    [JsonPropertyName("FIRST_USED_AT")]
    public DateTime? FirstUsedAt { get; set; }
}

/// <summary>One row of LocalData/PA_SMART_AUTH_CODE.json.</summary>
public class SmartAuthCodeFileRecord
{
    /// <summary>CODE_HASH.</summary>
    [JsonPropertyName("CODE_HASH")]
    public string CodeHash { get; set; } = string.Empty;

    /// <summary>CLIENT_ID.</summary>
    [JsonPropertyName("CLIENT_ID")]
    public string ClientId { get; set; } = string.Empty;

    /// <summary>REDIRECT_URI.</summary>
    [JsonPropertyName("REDIRECT_URI")]
    public string RedirectUri { get; set; } = string.Empty;

    /// <summary>SCOPE.</summary>
    [JsonPropertyName("SCOPE")]
    public string Scope { get; set; } = string.Empty;

    /// <summary>CODE_CHALLENGE.</summary>
    [JsonPropertyName("CODE_CHALLENGE")]
    public string CodeChallenge { get; set; } = string.Empty;

    /// <summary>LAUNCH_ID.</summary>
    [JsonPropertyName("LAUNCH_ID")]
    public string LaunchId { get; set; } = string.Empty;

    /// <summary>USER_ID.</summary>
    [JsonPropertyName("USER_ID")]
    public string UserId { get; set; } = string.Empty;

    /// <summary>PRACTITIONER_ID.</summary>
    [JsonPropertyName("PRACTITIONER_ID")]
    public string? PractitionerId { get; set; }

    /// <summary>EXPIRES_AT (UTC).</summary>
    [JsonPropertyName("EXPIRES_AT")]
    public DateTime ExpiresAt { get; set; }
}
