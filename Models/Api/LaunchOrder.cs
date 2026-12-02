namespace EhrSmartLaunch.Reference.Models.Api;

/// <summary>
/// One order of a launch. Stored in PA_SMART_LAUNCH.ORDERS_JSON as {"OrderID":"...","OrderType":"..."}.
/// </summary>
public class LaunchOrder
{
    /// <summary>EHR order id (= CRD order-sign decisions[].orderId).</summary>
    public string OrderID { get; set; } = string.Empty;

    /// <summary>
    /// FHIR resource type of the order: ServiceRequest (CPT code) or MedicationRequest (HCPCS code).
    /// Used to build fhirContext ({OrderType}/{OrderID}).
    /// </summary>
    public string OrderType { get; set; } = string.Empty;
}
