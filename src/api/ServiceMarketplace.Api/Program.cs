using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using ServiceMarketplace.Api.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Consistent RFC-7807 error responses.
builder.Services.AddProblemDetails();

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

var app = builder.Build();

// Migrate-on-startup — safe on the single Render instance (deployment gotcha). Applies any
// pending migrations, including the btree_gist extension + exclusion constraint.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseForwardedHeaders();   // MUST be first
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();