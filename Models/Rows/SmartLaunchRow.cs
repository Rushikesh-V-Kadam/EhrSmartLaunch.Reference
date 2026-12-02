using EhrSmartLaunch.Reference.Models.Api;

namespace EhrSmartLaunch.Reference.Models.Rows;

/// <summary>
/// One row of PA_SMART_LAUNCH: one click on the DTR button (written by A1, read by S1 and S3).
/// </summary>
public class SmartLaunchRow
{
    /// <summary>LAUNCH_ID VARCHAR2(64): 32 hex characters, cryptographic random.</summary>
    public string LaunchId { get; set; } = string.Empty;

    /// <summary>INSURANCE_PLAN_ID NUMBER(10): payer (CRD decisions[].insurancePlanId).</summary>
    public int InsurancePlanId { get; set; }

    /// <summary>PATIENT_ID VARCHAR2(64): token response "patient".</summary>
    public string PatientId { get; set; } = string.Empty;

    /// <summary>ENCOUNTER_ID VARCHAR2(64): token response "encounter" (optional).</summary>
    public string? EncounterId { get; set; }

    /// <summary>USER_PRACTITIONER_ID VARCHAR2(64): clinician who clicked (fhirUser).</summary>
    public string? UserPractitionerId { get; set; }

    /// <summary>COVERAGE_ID VARCHAR2(64): fhirContext Coverage/{id} (optional).</summary>
    public string? CoverageId { get; set; }

    /// <summary>ORDERS_JSON CLOB, read as a list.</summary>
    public List<LaunchOrder> Orders { get; set; } = new List<LaunchOrder>();

    /// <summary>APP_URL VARCHAR2(2000): CRD link.url.</summary>
    public string AppUrl { get; set; } = string.Empty;

    /// <summary>APP_CONTEXT CLOB: CRD link.appContext, unchanged.</summary>
    public string? AppContext { get; set; }

    /// <summary>CREATED_AT TIMESTAMP (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>EXPIRES_AT TIMESTAMP (UTC).</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>FIRST_USED_AT TIMESTAMP (UTC): set by the first S1 call.</summary>
    public DateTime? FirstUsedAt { get; set; }
}
