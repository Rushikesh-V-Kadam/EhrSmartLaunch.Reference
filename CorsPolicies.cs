using Microsoft.AspNetCore.Cors.Infrastructure;

namespace EhrSmartLaunch.Reference;

/// <summary>
/// CORS policies. S3 (token) and S4 (jwks) are called directly from browser-based payer apps, so any origin may call
/// them. A1, S1 and S2 do not need CORS (A1 is called by the EHR's own screen; S1 and S2 are page navigations).
/// </summary>
public static class CorsPolicies
{
    /// <summary>Name of the open policy used by S3 and S4.</summary>
    public const string SmartPublic = "SmartPublic";

    /// <summary>Registers the policies (used in Program.cs instead of a lambda).</summary>
    public static void Configure(CorsOptions options)
    {
        options.AddPolicy(SmartPublic, BuildSmartPublic);
    }

    private static void BuildSmartPublic(CorsPolicyBuilder policy)
    {
        policy.AllowAnyOrigin();
        policy.AllowAnyHeader();
        policy.WithMethods("GET", "POST");
    }
}
