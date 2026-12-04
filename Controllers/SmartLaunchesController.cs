using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Services;

namespace EhrSmartLaunch.Reference.Controllers;

/// <summary>
/// A1: creates a SMART launch for the payer's DTR app and returns the URL that opens it.
/// Called by the EHR screen when the clinician clicks the DTR button of an order whose CRD order-sign decision has
/// callDtr = true and a message with link.type = "smart". Uses the client data-API answer format.
/// </summary>
[ApiController]
[Route("api/prior-auth-data/smart-launches")]
// DEMO: lets the React demo app call A1 from the browser (origins in Cors:DemoAppOrigins).
[EnableCors(CorsPolicies.DemoApp)]
[Produces("application/json")]
[Tags("1. Launch (called by the EHR)")]
public class SmartLaunchesController : ControllerBase
{
    private readonly SmartLaunchService _service;
    private readonly ILogger<SmartLaunchesController> _logger;

    /// <summary>Created by dependency injection.</summary>
    public SmartLaunchesController(SmartLaunchService service, ILogger<SmartLaunchesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>A1 - Create a launch (one PA_SMART_LAUNCH row) and get the launch URL.</summary>
    /// <remarks>
    /// The values come from the stored CRD order-sign response and the EHR session. Example request:
    ///
    ///     {
    ///       "InsurancePlanID": 1001,
    ///       "PatientID": "pat-2",
    ///       "EncounterID": "enc-2",
    ///       "UserPractitionerID": "prac-3",
    ///       "CoverageID": "cov-2",
    ///       "Orders": [ { "OrderID": "ord-2-home-pd", "OrderType": "ServiceRequest" } ],
    ///       "AppUrl": "https://dtr.payer.example/launch",
    ///       "AppContext": "{\"questionnaire\":[\"http://example.org/fhir/Questionnaire/home-dialysis-adaptive\"]}"
    ///     }
    ///
    /// Example answer:
    ///
    ///     {
    ///       "SmartLaunchDetail": {
    ///         "LaunchID": "7f3c2a9e41d84b6c9a0e5d1f2b3c4d5e",
    ///         "LaunchUrl": "https://dtr.payer.example/launch?iss=https%3A%2F%2Ffhir.provider.example%2FFHIRAPI%2Ffhir%2Fr4&amp;launch=7f3c2a9e41d84b6c9a0e5d1f2b3c4d5e",
    ///         "Iss": "https://fhir.provider.example/FHIRAPI/fhir/r4",
    ///         "ExpiresAt": "2026-12-02T10:15:00Z"
    ///       },
    ///       "TOKEN_EXPIRED": "",
    ///       "ERROR_MESSAGE": ""
    ///     }
    ///
    /// The EHR opens LaunchUrl in a new browser window or tab (not an iframe). Every click = a new launch.
    /// </remarks>
    /// <response code="200">SmartLaunchDetail = the new launch; or null with the reason in ERROR_MESSAGE.</response>
    /// <response code="500">Unexpected error (database not reachable ...); ERROR_MESSAGE has a short reason.</response>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(SmartLaunchCreateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(SmartLaunchCreateResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create([FromBody] SmartLaunchCreateRequest request, CancellationToken cancellationToken)
    {
        try
        {
            string? problem = _service.Validate(request);
            if (problem != null)
            {
                return Ok(SmartLaunchCreateResponse.Failure(problem));
            }
            SmartLaunchCreated created = await _service.CreateAsync(request, cancellationToken);
            return Ok(SmartLaunchCreateResponse.Success(created));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "A1 smart-launches failed.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                SmartLaunchCreateResponse.Failure("The launch could not be created. See the server log."));
        }
    }
}
