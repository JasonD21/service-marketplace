using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Resend;
using ServiceMarketplace.Api.Availability;
using ServiceMarketplace.Api.Bookings;
using ServiceMarketplace.Api.Catalog;
using ServiceMarketplace.Api.Identity;
using ServiceMarketplace.Api.Infrastructure.Auth;
using ServiceMarketplace.Api.Infrastructure.Email;
using ServiceMarketplace.Api.Infrastructure.Jobs;
using ServiceMarketplace.Api.Infrastructure.Paystack;
using ServiceMarketplace.Api.Infrastructure.Persistence;
using ServiceMarketplace.Api.Platform;
using ServiceMarketplace.Api.Providers;

var builder = WebApplication.CreateBuilder(args);

// Consistent RFC-7807 error responses.
builder.Services.AddProblemDetails();

// Serialize enums as their string names (matches the DB storage + a clean client contract:
// "Instant"/"Request", not 0/1) — applied to Minimal API request binding and responses.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// EF Core / Neon Postgres — snake_case naming so the model lines up with the schema
// (including the raw-SQL exclusion constraint).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
           .UseSnakeCaseNamingConvention());

// CORS — config-driven, applied in ALL environments (not gated to Development).
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

// Behind Render's TLS-terminating proxy: trust forwarded scheme + client IP.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();   // .NET 10 (was KnownNetworks)
    options.KnownProxies.Clear();
});

// ── Auth (Chunk 3) ───────────────────────────────────────────────────────────
// Typed config. Secrets (Jwt:SigningKey, Resend:ApiKey) come from user-secrets / env vars.
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new();
// Fail fast, not cryptically: an auth-bearing API with no (or a too-short) HS256 key is
// misconfigured. HS256 requires a >=256-bit (32-byte) key.
if (Encoding.UTF8.GetByteCount(jwt.SigningKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:SigningKey is missing or shorter than 32 bytes. Set it via user-secrets " +
        "(dotnet user-secrets set \"Jwt:SigningKey\" \"<>=32-byte value>\") or an env var.");
}
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey));

// Identity backs the user store + magic-link token issuance; no roles table (decision 1),
// no password flows — magic link only. UserManager<ApplicationUser> is what services resolve.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
}).AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep claim names verbatim (sub/email/role) — no legacy SOAP-URI remapping.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("PlatformAdmin", policy => policy.RequireRole("admin"));

// Per-email throttle for magic-link requests lives here (in-memory; single instance — §8.1).
builder.Services.AddMemoryCache();

// Transport-level guard on the auth endpoints: caps requests per client IP so token
// verify/refresh can't be brute-forced or the mailer abused. In-memory, single instance.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

// Auth services. JwtIssuer is stateless (config only) → singleton; the rest touch the DbContext.
builder.Services.AddSingleton<JwtIssuer>();
builder.Services.AddScoped<AuthClaimsFactory>();
builder.Services.AddScoped<RefreshTokenService>();
builder.Services.AddScoped<AuthTokenService>();
builder.Services.AddScoped<MagicLinkService>();

// FluentValidation validators (request DTOs) — resolved by the reusable ValidationFilter<T>.
builder.Services.AddValidatorsFromAssemblyContaining<MagicLinkRequest>();

// Email: real Resend when a key is present, else the console dev sink (so local auth works
// without a Resend domain — §7.2).
var resendKey = builder.Configuration["Resend:ApiKey"];
if (!string.IsNullOrWhiteSpace(resendKey))
{
    builder.Services.AddResend(o => o.ApiToken = resendKey);
    builder.Services.AddScoped<IEmailSender, ResendEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, ConsoleEmailSender>();
}

// ── Paystack (Chunk 4) ─────────────────────────────────────────────────────────
// Typed HttpClient with the base address + Bearer secret key set at registration. No official
// .NET SDK — a thin PaystackClient wraps the REST API. Amounts are ZAR minor units (cents).
builder.Services.Configure<PaystackOptions>(builder.Configuration.GetSection(PaystackOptions.SectionName));
var paystack = builder.Configuration.GetSection(PaystackOptions.SectionName).Get<PaystackOptions>() ?? new();
builder.Services.AddHttpClient<PaystackClient>(client =>
{
    client.BaseAddress = new Uri(paystack.BaseUrl);
    if (!string.IsNullOrWhiteSpace(paystack.SecretKey))
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", paystack.SecretKey);
});

// Providers domain (payout onboarding + profile).
builder.Services.AddScoped<ProviderService>();
// Catalog domain (provider services).
builder.Services.AddScoped<CatalogService>();
// Availability domain (recurring rules + date exceptions).
builder.Services.AddScoped<AvailabilityService>();
// Public discovery (browse/search, provider + service detail, availability).
builder.Services.AddScoped<DiscoveryService>();
// Bookings domain (state machine; money stubbed until Chunk 7).
builder.Services.AddScoped<BookingService>();

// ── Hangfire (Chunk 6, §6.5) ───────────────────────────────────────────────────
// In-process on the single instance, storage on Neon (same DB, hangfire schema). Runs the
// per-booking timers (request expiry, auto-complete at slot end — the Chunk 7 escrow release
// attaches there) plus the periodic safety-net sweep. The GitHub Actions heartbeat keeps it warm.
builder.Services.AddHangfire(cfg => cfg
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(o =>
        o.UseNpgsqlConnection(builder.Configuration.GetConnectionString("Default"))));
builder.Services.AddHangfireServer();
builder.Services.AddScoped<BookingJobs>();

var app = builder.Build();

// Migrate-on-startup — safe on the single Render instance (deployment gotcha). Applies any
// pending migrations, including the btree_gist extension + exclusion constraint. Also ensures the
// PlatformSettings singleton exists (required for slot lead-time/horizon bounds; the full demo
// seed is Chunk 13).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    if (!db.PlatformSettings.Any())
    {
        db.PlatformSettings.Add(new PlatformSettings());
        db.SaveChanges();
    }
}

app.UseForwardedHeaders();   // MUST be first
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapAuthEndpoints();
app.MapProviderEndpoints();
app.MapCatalogEndpoints();
app.MapAvailabilityEndpoints();
app.MapDiscoveryEndpoints();
app.MapBookingEndpoints();
app.MapProviderBookingEndpoints();

// §9 ops: the Hangfire dashboard, admin-only (JWT bearer — usable with a token, never anonymous).
app.MapHangfireDashboard("/hangfire").RequireAuthorization("PlatformAdmin");

// The §6.5 safety-net sweep — idempotent, every 10 minutes.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<IRecurringJobManager>()
        .AddOrUpdate<BookingJobs>("booking-sweep", j => j.SweepAsync(), "*/10 * * * *");
}

app.Run();
