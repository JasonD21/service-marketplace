using System.Security.Claims;
using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Availability;

/// <summary>
/// Provider-owned availability CRUD (`/api/provider/availability/{rules,exceptions}`). Owner-scoped
/// by <c>userId</c>; both rules and exceptions hard-delete. The public slot generator (§6.2) reads
/// these in the discovery chunk section.
/// </summary>
public static class AvailabilityEndpoints
{
    public static void MapAvailabilityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/provider/availability").RequireAuthorization();

        // ── Rules ──────────────────────────────────────────────────────────────
        group.MapGet("/rules", async (ClaimsPrincipal user, AvailabilityService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var rules = await svc.ListRulesAsync(userId, ct);
            return rules is null
                ? Results.Problem(title: "Not a provider", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(rules.Select(AvailabilityService.ToDto));
        });

        group.MapPost("/rules", async (
            CreateRuleRequest body, ClaimsPrincipal user, AvailabilityService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var rule = await svc.CreateRuleAsync(userId, body, ct);
            return rule is null
                ? Results.Problem(title: "Not a provider", statusCode: StatusCodes.Status404NotFound)
                : Results.Created($"/api/provider/availability/rules/{rule.Id}", AvailabilityService.ToDto(rule));
        }).WithValidation<CreateRuleRequest>();

        group.MapPut("/rules/{id:guid}", async (
            Guid id, UpdateRuleRequest body, ClaimsPrincipal user, AvailabilityService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var rule = await svc.UpdateRuleAsync(userId, id, body, ct);
            return rule is null
                ? Results.Problem(title: "Rule not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(AvailabilityService.ToDto(rule));
        }).WithValidation<UpdateRuleRequest>();

        group.MapDelete("/rules/{id:guid}", async (
            Guid id, ClaimsPrincipal user, AvailabilityService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            return await svc.DeleteRuleAsync(userId, id, ct)
                ? Results.NoContent()
                : Results.Problem(title: "Rule not found", statusCode: StatusCodes.Status404NotFound);
        });

        // ── Exceptions ─────────────────────────────────────────────────────────
        group.MapGet("/exceptions", async (ClaimsPrincipal user, AvailabilityService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var exceptions = await svc.ListExceptionsAsync(userId, ct);
            return exceptions is null
                ? Results.Problem(title: "Not a provider", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(exceptions.Select(AvailabilityService.ToDto));
        });

        group.MapPost("/exceptions", async (
            CreateExceptionRequest body, ClaimsPrincipal user, AvailabilityService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var exception = await svc.CreateExceptionAsync(userId, body, ct);
            return exception is null
                ? Results.Problem(title: "Not a provider", statusCode: StatusCodes.Status404NotFound)
                : Results.Created($"/api/provider/availability/exceptions/{exception.Id}", AvailabilityService.ToDto(exception));
        }).WithValidation<CreateExceptionRequest>();

        group.MapDelete("/exceptions/{id:guid}", async (
            Guid id, ClaimsPrincipal user, AvailabilityService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            return await svc.DeleteExceptionAsync(userId, id, ct)
                ? Results.NoContent()
                : Results.Problem(title: "Exception not found", statusCode: StatusCodes.Status404NotFound);
        });
    }
}
