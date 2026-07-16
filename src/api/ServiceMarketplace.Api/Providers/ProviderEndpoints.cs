using System.Security.Claims;
using ServiceMarketplace.Api.Common;
using ServiceMarketplace.Api.Infrastructure.Paystack;

namespace ServiceMarketplace.Api.Providers;

/// <summary>
/// The §9 provider onboarding + profile surface (`/api/provider`). The whole group requires auth;
/// becoming a provider (`payout-account`) is open to any authenticated user (Cust→Prov), while the
/// profile reads/writes resolve the provider by `userId` and 404 for non-providers. The webhook
/// receiver and the listing/payout-ready gate arrive with their consumers in later chunks.
/// </summary>
public static class ProviderEndpoints
{
    public static void MapProviderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/provider").RequireAuthorization();

        // SA bank list for the payout form.
        group.MapGet("/banks", async (ProviderService svc, CancellationToken ct) =>
        {
            var banks = await svc.ListBanksAsync(ct);
            return Results.Ok(banks.Select(b => new BankDto(b.Name, b.Code)));
        });

        // Onboarding rollup — works for anyone (a non-provider gets "None").
        group.MapGet("/onboard/status", async (ClaimsPrincipal user, ProviderService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var profile = await svc.GetProfileAsync(userId, ct);
            return Results.Ok(profile is null
                ? new ProviderStatusDto("None", false, false)
                : ProviderService.ToStatus(profile));
        });

        // Become a provider + set up payouts (creates the profile on first call).
        group.MapPost("/payout-account", async (PayoutAccountRequest body, ClaimsPrincipal user, ProviderService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            try
            {
                var profile = await svc.SetupPayoutAsync(userId, body, ct);
                return Results.Ok(ProviderService.ToDto(profile));
            }
            catch (PaystackException ex)
            {
                return Results.Problem(
                    title: "Payout setup failed",
                    detail: ex.Message,
                    statusCode: StatusCodes.Status400BadRequest);
            }
        }).WithValidation<PayoutAccountRequest>();

        // Read / update the caller's own provider profile.
        group.MapGet("/me", async (ClaimsPrincipal user, ProviderService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var profile = await svc.GetProfileAsync(userId, ct);
            return profile is null
                ? Results.Problem(title: "Not a provider", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(ProviderService.ToDto(profile));
        });

        group.MapPut("/me", async (UpdateProfileRequest body, ClaimsPrincipal user, ProviderService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var profile = await svc.UpdateProfileAsync(userId, body, ct);
            return profile is null
                ? Results.Problem(title: "Not a provider", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(ProviderService.ToDto(profile));
        }).WithValidation<UpdateProfileRequest>();
    }
}
