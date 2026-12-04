using System.Globalization;
using Microsoft.Extensions.Options;
using EhrSmartLaunch.Reference.Configuration;
using EhrSmartLaunch.Reference.Data;
using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Models.Rows;

namespace EhrSmartLaunch.Reference.Services;

/// <summary>
/// A1: checks the request, saves the launch in PA_SMART_LAUNCH and builds the launch URL.
/// </summary>
public class SmartLaunchService
{
    private readonly ISmartLaunchRepository _launches;
    private readonly SmartSettings _settings;
    private readonly ILogger<SmartLaunchService> _logger;

    /// <summary>Created by dependency injection.</summary>
    public SmartLaunchService(ISmartLaunchRepository launches, IOptions<SmartSettings> settings, ILogger<SmartLaunchService> logger)
    {
        _launches = launches;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Checks the request. Returns null when it is valid, otherwise the reason (sent back in ERROR_MESSAGE).
    /// Lengths follow the PA_SMART_LAUNCH columns.
    /// </summary>
    public string? Validate(SmartLaunchCreateRequest request)
    {
        if (!request.InsurancePlanID.HasValue)
        {
            return "InsurancePlanID is required.";
        }
        if (string.IsNullOrWhiteSpace(request.PatientID) || request.PatientID.Length > 64)
        {
            return "PatientID is required (at most 64 characters).";
        }
        if (TooLong(request.EncounterID, 64) || TooLong(request.UserPractitionerID, 64) || TooLong(request.CoverageID, 64))
        {
            return "EncounterID, UserPractitionerID and CoverageID can have at most 64 characters.";
        }
        if (string.IsNullOrWhiteSpace(request.AppUrl) || request.AppUrl.Length > 2000 || !IsAllowedAppUrl(request.AppUrl))
        {
            return "AppUrl is required and must be an absolute https URL.";
        }
        if (request.Orders == null || request.Orders.Count == 0)
        {
            return "At least one order is required.";
        }
        foreach (LaunchOrder order in request.Orders)
        {
            if (string.IsNullOrWhiteSpace(order.OrderID) || order.OrderID.Length > 64)
            {
                return "Every order needs an OrderID (at most 64 characters).";
            }
            if (order.OrderType != "ServiceRequest" && order.OrderType != "MedicationRequest")
            {
                return "OrderType must be ServiceRequest or MedicationRequest.";
            }
        }
        return null;
    }

    /// <summary>Saves a new launch (request must be valid) and returns the launch URL.</summary>
    public async Task<SmartLaunchCreated> CreateAsync(SmartLaunchCreateRequest request, CancellationToken cancellationToken)
    {
        DateTime nowUtc = DateTime.UtcNow;

        SmartLaunchRow row = new SmartLaunchRow();
        row.LaunchId = SmartCrypto.NewLaunchId();
        row.InsurancePlanId = request.InsurancePlanID ?? 0;
        row.PatientId = request.PatientID!.Trim();
        row.EncounterId = EmptyToNull(request.EncounterID);
        row.UserPractitionerId = EmptyToNull(request.UserPractitionerID);
        row.CoverageId = EmptyToNull(request.CoverageID);
        row.Orders = request.Orders;
        row.AppUrl = request.AppUrl!.Trim();
        // The payer's appContext is stored exactly as received: never trim or re-format it.
        row.AppContext = string.IsNullOrEmpty(request.AppContext) ? null : request.AppContext;
        row.CreatedAt = nowUtc;
        row.ExpiresAt = nowUtc.AddMinutes(_settings.LaunchLifetimeMinutes);

        await _launches.InsertAsync(row, cancellationToken);
        _logger.LogInformation("SMART launch {LaunchId} created for insurance plan {InsurancePlanId}, {OrderCount} order(s).",
            row.LaunchId, row.InsurancePlanId, row.Orders.Count);

        string separator = row.AppUrl.Contains('?') ? "&" : "?";
        SmartLaunchCreated created = new SmartLaunchCreated();
        created.LaunchID = row.LaunchId;
        created.Iss = _settings.FhirBase;
        created.LaunchUrl = row.AppUrl + separator + "iss=" + Uri.EscapeDataString(_settings.FhirBase) + "&launch=" + row.LaunchId;
        created.ExpiresAt = row.ExpiresAt.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return created;
    }

    /// <summary>https, or http only for localhost tests.</summary>
    private static bool IsAllowedAppUrl(string value)
    {
        Uri? uri;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out uri))
        {
            return false;
        }
        if (uri.Scheme == Uri.UriSchemeHttps)
        {
            return true;
        }
        return uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback;
    }

    private static bool TooLong(string? value, int max)
    {
        return value != null && value.Length > max;
    }

    private static string? EmptyToNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return value.Trim();
    }
}
