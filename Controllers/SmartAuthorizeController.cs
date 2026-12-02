using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using EhrSmartLaunch.Reference.Configuration;
using EhrSmartLaunch.Reference.Models.Api;
using EhrSmartLaunch.Reference.Services;

namespace EhrSmartLaunch.Reference.Controllers;

/// <summary>
/// S1 (authorize) and S2 (IdP callback) of the SMART authorization server.
/// Both run in the clinician's browser (redirects). Their answers follow OAuth 2.0 / SMART, not the data-API format.
/// </summary>
[ApiController]
[Route("smart")]
[Tags("2. SMART authorization (called by the payer's app)")]
public class SmartAuthorizeController : ControllerBase
{
    /// <summary>Session key of the checked S1 request, read back by S2.</summary>
    public const string PendingSessionKey = "smart.pending";

    private readonly AuthorizeService _service;
    private readonly IPractitionerLookup _practitioners;
    private readonly SmartSettings _settings;
    private readonly ILogger<SmartAuthorizeController> _logger;

    /// <summary>Created by dependency injection.</summary>
    public SmartAuthorizeController(AuthorizeService service, IPractitionerLookup practitioners,
        IOptions<SmartSettings> settings, ILogger<SmartAuthorizeController> logger)
    {
        _service = service;
        _practitioners = practitioners;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>S1 - Authorize: the payer's app sends the clinician's browser here (published as authorization_endpoint).</summary>
    /// <remarks>
    /// Checks client_id and redirect_uri (error page, no redirect, when wrong), then response_type, state, aud, PKCE S256,
    /// launch and scopes (redirect with error=... when wrong). Then the clinician signs in at the IdP (if not yet signed in)
    /// and comes back through S2.
    /// </remarks>
    /// <response code="302">Redirect to the IdP sign-in, to S2, or back to the app with error=...</response>
    /// <response code="400">Error page: unknown client_id or redirect_uri not registered.</response>
    [HttpGet("authorize")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Authorize(
        [FromQuery(Name = "response_type")] string? responseType,
        [FromQuery(Name = "client_id")] string? clientId,
        [FromQuery(Name = "redirect_uri")] string? redirectUri,
        [FromQuery(Name = "launch")] string? launch,
        [FromQuery(Name = "scope")] string? scope,
        [FromQuery(Name = "state")] string? state,
        [FromQuery(Name = "aud")] string? aud,
        [FromQuery(Name = "code_challenge")] string? codeChallenge,
        [FromQuery(Name = "code_challenge_method")] string? codeChallengeMethod,
        CancellationToken cancellationToken)
    {
        try
        {
            AuthorizeCheckResult check = await _service.CheckAsync(responseType, clientId, redirectUri, launch, scope, state,
                aud, codeChallenge, codeChallengeMethod, cancellationToken);

            if (check.ShowErrorPage)
            {
                _logger.LogWarning("S1 refused (no redirect): {Reason} client_id={ClientId}", check.ErrorDescription, clientId);
                return ErrorPage(check.ErrorDescription ?? "Invalid request.");
            }
            if (check.Error != null || check.Pending == null)
            {
                _logger.LogWarning("S1 error {Error}: {Reason} client_id={ClientId}", check.Error, check.ErrorDescription, clientId);
                return RedirectToApp(redirectUri!, check.Error ?? "invalid_request", check.ErrorDescription, state);
            }

            await HttpContext.Session.LoadAsync(cancellationToken);
            HttpContext.Session.SetString(PendingSessionKey, JsonSerializer.Serialize(check.Pending));

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                // Already signed in to the EHR application (single sign-on): continue directly with S2.
                return Redirect(Url.Content("~/smart/idp-callback"));
            }

            // Sign in at the client's IdP (OpenID Connect). After sign-in the middleware forwards the browser to S2.
            AuthenticationProperties properties = new AuthenticationProperties();
            properties.RedirectUri = Url.Content("~/smart/idp-callback");
            return Challenge(properties, OpenIdConnectDefaults.AuthenticationScheme);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "S1 authorize failed.");
            return ErrorPage("The sign-in could not be started. Please try again from the EHR.");
        }
    }

    /// <summary>S2 - IdP callback (internal): the browser comes back here after signing in at the IdP.</summary>
    /// <remarks>
    /// Finds the EHR practitioner of the signed-in user, checks it is the launch's practitioner (setting
    /// Smart:RequireSamePractitioner), creates the one-time code (PA_SMART_AUTH_CODE, 2 minutes) and redirects to the
    /// app: {redirect_uri}?code=...&amp;state=...
    /// </remarks>
    /// <response code="302">Redirect to the payer app with code (or error=access_denied).</response>
    /// <response code="400">Error page: no pending SMART request in this browser session.</response>
    [HttpGet("idp-callback")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> IdpCallback(CancellationToken cancellationToken)
    {
        PendingAuthorization? pending = null;
        try
        {
            await HttpContext.Session.LoadAsync(cancellationToken);
            string? pendingJson = HttpContext.Session.GetString(PendingSessionKey);
            if (string.IsNullOrEmpty(pendingJson))
            {
                return ErrorPage("No SMART sign-in is in progress in this browser. Open the app again from the EHR.");
            }
            pending = JsonSerializer.Deserialize<PendingAuthorization>(pendingJson);
            HttpContext.Session.Remove(PendingSessionKey);
            if (pending == null)
            {
                return ErrorPage("No SMART sign-in is in progress in this browser. Open the app again from the EHR.");
            }

            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return RedirectToApp(pending.RedirectUri, "access_denied", "The user did not sign in.", pending.State);
            }

            string? userId = FindUserId(User);
            if (userId == null)
            {
                return RedirectToApp(pending.RedirectUri, "access_denied", "The signed-in user has no subject.", pending.State);
            }
            string? practitionerId = await _practitioners.FindPractitionerIdAsync(User, cancellationToken);

            if (_settings.RequireSamePractitioner && !string.IsNullOrWhiteSpace(pending.LaunchPractitionerId))
            {
                if (practitionerId == null || practitionerId != pending.LaunchPractitionerId)
                {
                    _logger.LogWarning("S2: signed-in practitioner {Practitioner} is not the launch practitioner.", practitionerId);
                    return RedirectToApp(pending.RedirectUri, "access_denied",
                        "The signed-in user is not the clinician who opened the app.", pending.State);
                }
            }

            string code = await _service.CreateCodeAsync(pending, userId, practitionerId, cancellationToken);
            Dictionary<string, string?> values = new Dictionary<string, string?>();
            values["code"] = code;
            values["state"] = pending.State;
            return Redirect(AuthorizeService.BuildRedirect(pending.RedirectUri, values));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "S2 idp-callback failed.");
            if (pending != null)
            {
                return RedirectToApp(pending.RedirectUri, "server_error", "The sign-in could not be completed.", pending.State);
            }
            return ErrorPage("The sign-in could not be completed. Please try again from the EHR.");
        }
    }

    /// <summary>The IdP subject of the user: "sub", or the standard name identifier claim.</summary>
    private static string? FindUserId(ClaimsPrincipal user)
    {
        Claim? sub = user.FindFirst("sub");
        if (sub == null)
        {
            sub = user.FindFirst(ClaimTypes.NameIdentifier);
        }
        if (sub == null || string.IsNullOrWhiteSpace(sub.Value))
        {
            return null;
        }
        return sub.Value.Length > 200 ? sub.Value.Substring(0, 200) : sub.Value;
    }

    private RedirectResult RedirectToApp(string redirectUri, string error, string? description, string? state)
    {
        Dictionary<string, string?> values = new Dictionary<string, string?>();
        values["error"] = error;
        values["error_description"] = description;
        values["state"] = state;
        return Redirect(AuthorizeService.BuildRedirect(redirectUri, values));
    }

    private ContentResult ErrorPage(string message)
    {
        ContentResult page = new ContentResult();
        page.StatusCode = StatusCodes.Status400BadRequest;
        page.ContentType = "text/html; charset=utf-8";
        page.Content = "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Sign-in error</title></head>" +
                       "<body style=\"font-family:sans-serif;margin:40px\"><h2>The payer application could not be opened</h2><p>" +
                       HtmlEncoder.Default.Encode(message) + "</p></body></html>";
        return page;
    }
}
