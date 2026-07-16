using System.Security.Claims;
using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Catalog;

/// <summary>
/// Catalog surface: provider-owned service CRUD (`/api/provider/services`) and the public service
/// read (`/api/services/{id}`). Creation is gated on payout-ready; edits/deletes are owner-scoped
/// (a non-owned id reads as 404, not 403 — no existence leak).
/// </summary>
public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var mine = app.MapGroup("/api/provider/services").RequireAuthorization();

        mine.MapGet("/", async (ClaimsPrincipal user, CatalogService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var services = await svc.ListMineAsync(userId, ct);
            return Results.Ok(services.Select(CatalogService.ToDto));
        });

        mine.MapPost("/", async (
            CreateServiceRequest body, ClaimsPrincipal user, CatalogService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var (gate, service) = await svc.CreateAsync(userId, body, ct);
            return gate switch
            {
                ProviderWriteGate.NotProvider => Results.Problem(
                    title: "Not a provider", statusCode: StatusCodes.Status404NotFound),
                ProviderWriteGate.NotPayoutReady => Results.Problem(
                    title: "Set up payouts first",
                    detail: "Add a payout account before listing services.",
                    statusCode: StatusCodes.Status403Forbidden),
                _ => Results.Created($"/api/services/{service!.Id}", CatalogService.ToDto(service))
            };
        }).WithValidation<CreateServiceRequest>();

        mine.MapPut("/{id:guid}", async (
            Guid id, UpdateServiceRequest body, ClaimsPrincipal user, CatalogService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var service = await svc.UpdateAsync(userId, id, body, ct);
            return service is null
                ? Results.Problem(title: "Service not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(CatalogService.ToDto(service));
        }).WithValidation<UpdateServiceRequest>();

        mine.MapDelete("/{id:guid}", async (
            Guid id, ClaimsPrincipal user, CatalogService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var ok = await svc.DeactivateAsync(userId, id, ct);
            return ok
                ? Results.NoContent()
                : Results.Problem(title: "Service not found", statusCode: StatusCodes.Status404NotFound);
        });

        // Public service detail (active only).
        app.MapGet("/api/services/{id:guid}", async (Guid id, CatalogService svc, CancellationToken ct) =>
        {
            var service = await svc.GetActivePublicAsync(id, ct);
            return service is null
                ? Results.Problem(title: "Service not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(CatalogService.ToDto(service));
        });
    }
}
