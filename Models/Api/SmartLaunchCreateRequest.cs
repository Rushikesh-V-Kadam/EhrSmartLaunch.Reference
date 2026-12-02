namespace EhrSmartLaunch.Reference.Models.Api;

/// <summary>
/// Body of A1 POST /api/prior-auth-data/smart-launches. Filled by the EHR screen from the stored CRD order-sign
/// response (the decision the clinician clicked) and from the EHR session.
/// </summary>
public class SmartLaunchCreateRequest
{
    /// <summary>Required. CRD decisions[].insurancePlanId.</summary>
    public int? InsurancePlanID { get; set; }

    /// <summary>Required. EHR patient id of the open chart (= FHIR Patient.id).</summary>
    public string? PatientID { get; set; }

    /// <summary>Optional. Current encounter.</summary>
    public string? EncounterID { get; set; }

    /// <summary>Optional. Practitioner id of the clinician signed in to the EHR who clicked the button.</summary>
    public string? UserPractitionerID { get; set; }

    /// <summary>Optional. CRD decisions[].coverageId.</summary>
    public string? CoverageID { get; set; }

    /// <summary>Required, at least one. The order(s) of the decision.</summary>
    public List<LaunchOrder> Orders { get; set; } = new List<LaunchOrder>();

    /// <summary>Required. CRD decisions[].messages[].link.url where link.type = "smart", unchanged.</summary>
    public string? AppUrl { get; set; }

    /// <summary>Optional. CRD decisions[].messages[].link.appContext of the same message, unchanged.</summary>
    public string? AppContext { get; set; }
}
