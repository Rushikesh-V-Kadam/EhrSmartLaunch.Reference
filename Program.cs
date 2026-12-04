using System.Reflection;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using EhrSmartLaunch.Reference;
using EhrSmartLaunch.Reference.Configuration;
using EhrSmartLaunch.Reference.Data;
using EhrSmartLaunch.Reference.Data.LocalFile;
using EhrSmartLaunch.Reference.Services;

// Reference implementation of the DTR SMART App Launch on the EHR side:
//   A1 POST /api/prior-auth-data/smart-launches   (EHR screen)       -> PA_SMART_LAUNCH
//   S1 GET  /smart/authorize                      (payer app)        -> PA_SMART_CLIENT, PA_SMART_LAUNCH
//   S2 GET  /smart/idp-callback                   (after IdP sign-in) -> PA_SMART_AUTH_CODE
//   S3 POST /smart/token                          (payer app)        -> PA_SMART_AUTH_CODE, PA_SMART_LAUNCH
//   S4 GET  /smart/jwks                           (provider FHIR API)
// Configuration is passed to named methods (no lambdas), as the project's coding rules require.

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<SmartSettings>(builder.Configuration.GetSection(SmartSettings.SectionName));
builder.Services.Configure<IdpSettings>(builder.Configuration.GetSection(IdpSettings.SectionName));
builder.Services.Configure<StorageSettings>(builder.Configuration.GetSection(StorageSettings.SectionName));

// Data access. Storage:Provider chooses where the three SMART tables are kept:
//   Oracle    = EHR Oracle database (one connection per operation; the driver pools them).
//   LocalFile = DEMO ONLY: one JSON file per table (LocalData/PA_SMART_*.json) until the client's database is ready.
StorageSettings storage = new StorageSettings();
builder.Configuration.GetSection(StorageSettings.SectionName).Bind(storage);
if (storage.IsLocalFile)
{
    builder.Services.AddSingleton<LocalFileTableStore>();
    builder.Services.AddScoped<ISmartClientRepository, LocalFileSmartClientRepository>();
    builder.Services.AddScoped<ISmartLaunchRepository, LocalFileSmartLaunchRepository>();
    builder.Services.AddScoped<ISmartAuthCodeRepository, LocalFileSmartAuthCodeRepository>();
}
else if (storage.IsOracle)
{
    builder.Services.AddSingleton<OracleConnectionFactory>();
    builder.Services.AddScoped<ISmartClientRepository, SmartClientRepository>();
    builder.Services.AddScoped<ISmartLaunchRepository, SmartLaunchRepository>();
    builder.Services.AddScoped<ISmartAuthCodeRepository, SmartAuthCodeRepository>();
}
else
{
    throw new InvalidOperationException("Storage:Provider must be '" + StorageSettings.OracleProvider + "' or '" +
                                        StorageSettings.LocalFileProvider + "' (found '" + storage.Provider + "').");
}

// Services.
builder.Services.AddSingleton<TokenSigningService>();
builder.Services.AddScoped<IPractitionerLookup, ClaimPractitionerLookup>();
builder.Services.AddScoped<SmartLaunchService>();
builder.Services.AddScoped<AuthorizeService>();
builder.Services.AddScoped<TokenService>();

// Controllers: property names exactly as declared (PascalCase for A1, fixed OAuth names via attributes),
// and our own validation answers (data-API envelope / OAuth errors) instead of the automatic 400 ProblemDetails.
builder.Services.AddControllers(ConfigureMvc).AddJsonOptions(ConfigureJson);
builder.Services.Configure<ApiBehaviorOptions>(ConfigureApiBehavior);

// S1 keeps the checked request in the server-side session while the clinician signs in at the IdP.
// Use a distributed cache (e.g. Redis or SQL) instead of memory when the EHR runs on more than one server.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(ConfigureSession);

// Clinician sign-in: cookie for the EHR application + OpenID Connect with the client's IdP (any IdP).
builder.Services.AddAuthentication(ConfigureAuthentication)
    .AddCookie()
    .AddOpenIdConnect();
builder.Services.AddOptions<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme)
    .Configure<IOptions<IdpSettings>>(ConfigureOpenIdConnect);
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure(ConfigureCookie);

builder.Services.AddCors(CorsPolicies.Configure);
// DEMO: lets the React demo app (other origin) call A1 from the browser. Origins in Cors:DemoAppOrigins.
builder.Services.AddOptions<CorsOptions>().Configure<IConfiguration>(CorsPolicies.ConfigureDemoApp);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(ConfigureSwagger);

WebApplication app = builder.Build();

if (storage.IsLocalFile)
{
    LocalFileTableStore localStore = app.Services.GetRequiredService<LocalFileTableStore>();
    app.Logger.LogWarning("Storage:Provider = LocalFile (DEMO ONLY). SMART tables are kept as JSON files in {Folder}.", localStore.Folder);
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

// ------------------------------------------------------------------ configuration methods

static void ConfigureMvc(MvcOptions options)
{
    // Non-nullable string properties must not become automatically [Required]: A1 checks the body itself.
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
}

static void ConfigureJson(Microsoft.AspNetCore.Mvc.JsonOptions options)
{
    options.JsonSerializerOptions.PropertyNamingPolicy = null;
    options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
}

static void ConfigureApiBehavior(ApiBehaviorOptions options)
{
    options.SuppressModelStateInvalidFilter = true;
}

static void ConfigureSession(SessionOptions options)
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.Name = ".EhrSmart.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
}

static void ConfigureAuthentication(AuthenticationOptions options)
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
}

static void ConfigureCookie(CookieAuthenticationOptions options)
{
    options.Cookie.Name = ".EhrSmart.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
}

static void ConfigureOpenIdConnect(OpenIdConnectOptions options, IOptions<IdpSettings> idpOptions)
{
    IdpSettings idp = idpOptions.Value;
    options.Authority = idp.Authority;
    options.ClientId = idp.ClientId;
    options.ClientSecret = idp.ClientSecret;
    options.CallbackPath = idp.CallbackPath;
    options.ResponseType = "code";
    options.UsePkce = true;
    options.SaveTokens = false;
    options.GetClaimsFromUserInfoEndpoint = true;
    // Keep the IdP claim names as they are ("sub", and the practitioner id claim).
    options.MapInboundClaims = false;
    options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
}

static void ConfigureSwagger(SwaggerGenOptions options)
{
    OpenApiInfo info = new OpenApiInfo();
    info.Title = "DTR SMART App Launch - EHR reference implementation";
    info.Version = "v1";
    info.Description = "A1 creates the launch (client data-API format). S1-S4 are the SMART authorization server " +
                       "(OAuth 2.0 / SMART formats). Tables: PA_SMART_CLIENT, PA_SMART_LAUNCH, PA_SMART_AUTH_CODE.";
    options.SwaggerDoc("v1", info);
    string xmlFile = Assembly.GetExecutingAssembly().GetName().Name + ".xml";
    string xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
}
