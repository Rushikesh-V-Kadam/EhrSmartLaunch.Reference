namespace EhrSmartLaunch.Reference.Models.Rows;

/// <summary>
/// One row of PA_SMART_CLIENT: a payer DTR app that may sign in. Maintained manually by the EHR team.
/// </summary>
public class SmartClientRow
{
    /// <summary>CLIENT_ID VARCHAR2(100): the client_id given to the payer.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>INSURANCE_PLAN_ID NUMBER(10): payer of the app; null = the app may use any launch.</summary>
    public int? InsurancePlanId { get; set; }

    /// <summary>CLIENT_NAME VARCHAR2(200): shown in log lines.</summary>
    public string? ClientName { get; set; }

    /// <summary>CLIENT_TYPE VARCHAR2(20): "public" or "confidential".</summary>
    public string ClientType { get; set; } = "public";

    /// <summary>CLIENT_SECRET_HASH VARCHAR2(64): base64url(SHA-256(secret)); confidential apps only.</summary>
    public string? ClientSecretHash { get; set; }

    /// <summary>REDIRECT_URIS_JSON CLOB, read as a list: the exact redirect URIs of the app.</summary>
    public List<string> RedirectUris { get; set; } = new List<string>();

    /// <summary>ALLOWED_SCOPES VARCHAR2(2000), space separated; null = every supported scope.</summary>
    public string? AllowedScopes { get; set; }

    /// <summary>ENABLED NUMBER(1): 1 = may sign in, 0 = blocked.</summary>
    public bool Enabled { get; set; }

    /// <summary>true when CLIENT_TYPE = confidential.</summary>
    public bool IsConfidential
    {
        get { return string.Equals(ClientType, "confidential", StringComparison.OrdinalIgnoreCase); }
    }
}
