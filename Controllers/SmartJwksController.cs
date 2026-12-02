using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using EhrSmartLaunch.Reference.Services;

namespace EhrSmartLaunch.Reference.Controllers;

/// <summary>
/// S4: the public keys that verify the tokens signed by S3 (published as jwks_uri).
/// Read by the provider FHIR API to check every access token. Public: contains no secret.
/// </summary>
[ApiController]
[Route("smart/jwks")]
[Produces("application/json")]
[EnableCors(CorsPolicies.SmartPublic)]
[Tags("2. SMART authorization (called by the payer's app)")]
public class SmartJwksController : ControllerBase
{
    private readonly TokenSigningService _signing;
    private readonly ILogger<SmartJwksController> _logger;

    /// <summary>Created by dependency injection.</summary>
    public SmartJwksController(TokenSigningService signing, ILogger<SmartJwksController> logger)
    {
        _signing = signing;
        _logger = logger;
    }

    /// <summary>S4 - JSON Web Key Set (public keys only).</summary>
    /// <remarks>
    /// Example: { "keys": [ { "kty": "RSA", "use": "sig", "alg": "RS256", "kid": "ehr-smart-1", "n": "0vx7...", "e": "AQAB" } ] }
    /// </remarks>
    /// <response code="200">The key set.</response>
    /// <response code="500">The key could not be read.</response>
    [HttpGet]
    [ProducesResponseType(typeof(Dictionary<string, object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public IActionResult Get()
    {
        try
        {
            Response.Headers["Cache-Control"] = "public, max-age=3600";
            return Ok(_signing.GetJwks());
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "S4 jwks failed.");
            return StatusCode(StatusCodes.Status500InternalServerError);
        }
    }
}
