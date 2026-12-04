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

    /// <summary>
    /// DEMO: name of the policy used by A1 so the React demo app (PriorAuthDemoApp) can call it from the browser.
    /// In the EHR application A1 is called by the EHR's own screen and does not need it.
    /// </summary>
    public const string DemoApp = "DemoApp";

    /// <summary>
    /// DEMO: registers <see cref="DemoApp"/> with the origins in Cors:DemoAppOrigins (e.g. "http://localhost:5400").
    /// No origins configured = no other origin may call A1.
    /// </summary>
    public static void ConfigureDemoApp(CorsOptions options, IConfiguration configuration)
    {
        string[]? origins = configuration.GetSection("Cors:DemoAppOrigins").Get<string[]>();
        CorsPolicyBuilder policy = new CorsPolicyBuilder();
        if (origins != null && origins.Length > 0)
        {
            policy.WithOrigins(origins);
        }
        policy.AllowAnyHeader();
        policy.WithMethods("POST");
        options.AddPolicy(DemoApp, policy.Build());
    }

    private static void BuildSmartPublic(CorsPolicyBuilder policy)
    {
        policy.AllowAnyOrigin();
        policy.AllowAnyHeader();
        policy.WithMethods("GET", "POST");
    }
}
