namespace EhrSmartLaunch.Reference.Models.Api;

/// <summary>
/// Answer of A1: the new launch and the URL that opens the payer's DTR app.
/// </summary>
public class SmartLaunchCreated
{
    /// <summary>32 hex characters, cryptographic random.</summary>
    public string LaunchID { get; set; } = string.Empty;

    /// <summary>{AppUrl}?iss={url-encoded FHIR base URL}&amp;launch={LaunchID}. Open it in a new browser window.</summary>
    public string LaunchUrl { get; set; } = string.Empty;

    /// <summary>FHIR API base URL (iss).</summary>
    public string Iss { get; set; } = string.Empty;

    /// <summary>UTC time after which the launch can no longer be used (ISO-8601 with Z).</summary>
    public string ExpiresAt { get; set; } = string.Empty;
}
