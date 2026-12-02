using System.Text;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Services;

namespace EhrSmartLaunch.Reference.Controllers;

/// <summary>
/// S3 token endpoint (published as token_endpoint). Called by the payer's app, often directly from the browser,
/// so CORS is open. Answers follow OAuth 2.0 / SMART: never the data-API format.
/// </summary>
[ApiController]
[Route("smart/token")]
[Produces("application/json")]
[EnableCors(CorsPolicies.SmartPublic)]
[Tags("2. SMART authorization (called by the payer's app)")]
public class SmartTokenController : ControllerBase
{
    private readonly TokenService _service;
    private readonly ILogger<SmartTokenController> _logger;

    /// <summary>Created by dependency injection.</summary>
    public SmartTokenController(TokenService service, ILogger<SmartTokenController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>S3 - Exchange the one-time code for the access token and the SMART launch context.</summary>
    /// <remarks>
    /// Form fields: grant_type=authorization_code, code, redirect_uri, code_verifier, and client_id for public apps.
    /// Confidential apps send Authorization: Basic base64(client_id:client_secret).
    ///
    /// Example answer:
    ///
    ///     {
    ///       "access_token": "eyJhbGciOiJSUzI1NiIs...",
    ///       "token_type": "Bearer",
    ///       "expires_in": 3600,
    ///       "scope": "launch openid fhirUser patient/Patient.rs patient/QuestionnaireResponse.cru",
    ///       "id_token": "eyJhbGciOiJSUzI1NiIs...",
    ///       "patient": "pat-2",
    ///       "encounter": "enc-2",
    ///       "fhirContext": [ { "reference": "ServiceRequest/ord-2-home-pd" }, { "reference": "Coverage/cov-2" } ],
    ///       "appContext": "{\"questionnaire\":[\"http://example.org/fhir/Questionnaire/home-dialysis-adaptive\"]}",
    ///       "need_patient_banner": true
    ///     }
    /// </remarks>
    /// <response code="200">Access token and launch context.</response>
    /// <response code="400">OAuth error: invalid_request, invalid_grant, unsupported_grant_type.</response>
    /// <response code="401">OAuth error invalid_client.</response>
    /// <response code="500">OAuth error server_error.</response>
    [HttpPost]
    [Consumes("application/x-www-form-urlencoded")]
    [ProducesResponseType(typeof(SmartTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(OAuthError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(OAuthError), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(OAuthError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Token(
        [FromForm(Name = "grant_type")] string? grantType,
        [FromForm(Name = "code")] string? code,
        [FromForm(Name = "redirect_uri")] string? redirectUri,
        [FromForm(Name = "code_verifier")] string? codeVerifier,
        [FromForm(Name = "client_id")] string? clientId,
        CancellationToken cancellationToken)
    {
        // Token answers must never be cached (OAuth 2.0).
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
        try
        {
            string? basicClientId = null;
            string? basicSecret = null;
            ReadBasicCredentials(out basicClientId, out basicSecret);

            TokenResult result = await _service.IssueAsync(grantType, code, redirectUri, codeVerifier, clientId,
                basicClientId, basicSecret, cancellationToken);
            if (result.Token != null)
            {
                return Ok(result.Token);
            }
            if (result.StatusCode == StatusCodes.Status401Unauthorized)
            {
                Response.Headers["WWW-Authenticate"] = "Basic";
            }
            _logger.LogWarning("S3 error {Error}: {Reason}", result.Error?.Error, result.Error?.ErrorDescription);
            return StatusCode(result.StatusCode, result.Error);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "S3 token failed.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                OAuthError.Create("server_error", "The token could not be issued."));
        }
    }

    /// <summary>Reads Authorization: Basic base64(urlencode(client_id):urlencode(secret)) when present.</summary>
    private void ReadBasicCredentials(out string? clientId, out string? secret)
    {
        clientId = null;
        secret = null;
        string header = Request.Headers["Authorization"].ToString();
        if (!header.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        string decoded;
        try
        {
            decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header.Substring(6).Trim()));
        }
        catch (FormatException)
        {
            return;
        }
        int colon = decoded.IndexOf(':');
        if (colon <= 0)
        {
            return;
        }
        clientId = Uri.UnescapeDataString(decoded.Substring(0, colon));
        secret = Uri.UnescapeDataString(decoded.Substring(colon + 1));
    }
}
