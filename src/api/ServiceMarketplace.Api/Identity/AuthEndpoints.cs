using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Api.Common;
using ServiceMarketplace.Api.Infrastructure.Auth;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Identity;

/// <summary>
/// The §9 auth surface: <c>/api/auth/{magic/request,magic/verify,refresh,logout,me,demo-login}</c>.
/// Sensitive endpoints sit behind the IP rate-limit policy; request bodies are FluentValidated.
/// </summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");
        var authOptions = app.ServiceProvider.GetRequiredService<IOptions<AuthOptions>>().Value;

        // POST /magic/request — enumeration-safe: always the same 202, whether or not the email
        // is known and whether or not the throttle dropped it.
        group.MapPost("/magic/request", async (MagicLinkRequest body, MagicLinkService service, CancellationToken ct) =>
            {
                await service.RequestAsync(body.Email, ct);
                return TypedResults.Accepted(
                    (string?)null,
                    new { message = "If that email is registered, a sign-in link is on its way." }
                );
            })
            .WithValidation<MagicLinkRequest>()
            .RequireRateLimiting("auth");

        // POST /magic/verify — consume the single-use token, issue tokens.
        group.MapPost("/magic/verify", async (MagicLinkVerifyRequest body, MagicLinkService service, CancellationToken ct) =>
            {
                var result = await service.VerifyAsync(body.Token, ct);
                if (!result.Success)
                    return Results.Problem(
                        title: "Invalid or expired link",
                        detail: "This sign-in link is invalid, already used, or expired. Request a new one.",
                        statusCode: StatusCodes.Status400BadRequest
                    );

                return Results.Ok(ToResponse(result.Tokens!, result.IsNewUser));
            })
            .WithValidation<MagicLinkVerifyRequest>()
            .RequireRateLimiting("auth");

        // POST /refresh — rotate. Invalid or replayed tokens are a flat 401.
        group.MapPost("/refresh", async (RefreshRequest body, AuthTokenService tokens, CancellationToken ct) =>
            {
                var result = await tokens.RefreshAsync(body.RefreshToken, ct);
                if (result.Status is not RefreshStatus.Ok)
                    return Results.Problem(
                        title: "Invalid refresh token",
                        detail: "The session could not be refreshed. Sign in again.",
                        statusCode: StatusCodes.Status401Unauthorized
                    );

                return Results.Ok(ToResponse(result.Tokens!));
            })
            .WithValidation<RefreshRequest>()
            .RequireRateLimiting("auth");

        // POST /logout — revoke the presented refresh token. Idempotent; possession is the
        // credential, so it works even with an expired access token.
        group.MapPost("/logout", async (LogoutRequest body, RefreshTokenService refresh, CancellationToken ct) =>
            {
                await refresh.RevokeAsync(body.RefreshToken, ct);
                return Results.NoContent();
            })
            .WithValidation<LogoutRequest>();

        // GET /me — identity from the caller's validated token.
        group.MapGet("/me", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
            {
                if (!Guid.TryParse(principal.FindFirstValue("sub"), out var userId))
                    return Results.Unauthorized();

                var user = await db.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == userId, ct);
                if (user is null)
                    return Results.Unauthorized();

                var roles = principal.FindAll("role").Select(c => c.Value).ToArray();
                Guid? providerId = Guid.TryParse(principal.FindFirstValue("provider_id"), out var pid)
                    ? pid : null;

                return Results.Ok(new UserSummary(user.Id, user.Email!, user.DisplayName, roles, providerId));
            })
            .RequireAuthorization();

        // POST /demo-login — seeded-persona session (the three demo doors). Mapped only when
        // enabled: a deliberate backdoor that issues sessions (incl. admin) with no email step.
        if (authOptions.DemoLoginEnabled)
        {
            group.MapPost("/demo-login", async (DemoLoginRequest body, UserManager<ApplicationUser> users,
                    AuthTokenService tokens, CancellationToken ct) =>
                {
                    var persona = DemoPersonas.Resolve(body.Persona);
                    if (persona is null)
                        return Results.Problem(
                            title: "Unknown persona", statusCode: StatusCodes.Status400BadRequest
                        );

                    var user = await GetOrCreateDemoUserAsync(users, persona.Value);
                    if (user is null)
                        return Results.Problem(
                            title: "Could not open demo session",
                            statusCode: StatusCodes.Status500InternalServerError
                        );

                    var pair = await tokens.IssueForUserAsync(user, ct);
                    return Results.Ok(ToResponse(pair));
                })
                .WithValidation<DemoLoginRequest>()
                .RequireRateLimiting("auth");
        }
    }

    private static AuthResponse ToResponse(AuthTokens t, bool isNewUser = false) =>
        new(t.AccessToken, t.AccessTokenExpiresAt, t.RefreshToken, t.RefreshTokenExpiresAt, isNewUser);

    private static async Task<ApplicationUser?> GetOrCreateDemoUserAsync(UserManager<ApplicationUser> users, DemoPersona persona)
    {
        var user = await users.FindByEmailAsync(persona.Email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = persona.Email,
                Email = persona.Email,
                DisplayName = persona.DisplayName,
                IsPlatformAdmin = persona.IsAdmin
            };
            var created = await users.CreateAsync(user);
            if (!created.Succeeded)
                return null;
        }
        else if (persona.IsAdmin && !user.IsPlatformAdmin)
        {
            // Keep an existing demo-admin row correct if the flag was ever cleared.
            user.IsPlatformAdmin = true;
            await users.UpdateAsync(user);
        }
        return user;
    }
}

internal readonly record struct DemoPersona(string Email, string DisplayName, bool IsAdmin);

internal static class DemoPersonas
{
    public static DemoPersona? Resolve(string persona) => persona switch
    {
        "customer" => new DemoPersona("demo.customer@marketplace.test", "Demo Customer", false),
        "provider" => new DemoPersona("demo.provider@marketplace.test", "Demo Provider", false),
        "admin" => new DemoPersona("demo.admin@marketplace.test", "Demo Admin", true),
        _ => null
    };
}
