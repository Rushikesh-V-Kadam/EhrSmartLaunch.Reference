using System.Security.Claims;
using Microsoft.Extensions.Options;
using EhrSmartLaunch.Reference.Configuration;

namespace EhrSmartLaunch.Reference.Services;

/// <summary>
/// Finds the EHR practitioner id of the user who signed in at the IdP (for fhirUser and the same-practitioner check).
/// </summary>
public interface IPractitionerLookup
{
    /// <summary>The practitioner id, or null when the user is not a known practitioner.</summary>
    Task<string?> FindPractitionerIdAsync(ClaimsPrincipal user, CancellationToken cancellationToken);
}

/// <summary>
/// Default lookup: reads the practitioner id from an IdP claim (setting Idp:PractitionerIdClaim).
/// TODO (EHR team): if your IdP has no such claim, replace this class with a lookup in the EHR user table
/// (e.g. by the user's email or IdP object id) and register it in Program.cs.
/// </summary>
public class ClaimPractitionerLookup : IPractitionerLookup
{
    private readonly IdpSettings _idp;

    /// <summary>Created by dependency injection.</summary>
    public ClaimPractitionerLookup(IOptions<IdpSettings> idp)
    {
        _idp = idp.Value;
    }

    /// <inheritdoc />
    public Task<string?> FindPractitionerIdAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        Claim? claim = user.FindFirst(_idp.PractitionerIdClaim);
        if (claim == null || string.IsNullOrWhiteSpace(claim.Value))
        {
            return Task.FromResult<string?>(null);
        }
        return Task.FromResult<string?>(claim.Value.Trim());
    }
}
