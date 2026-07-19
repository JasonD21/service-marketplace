using System.Security.Claims;
using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Bookings;

/// <summary>
/// Provider booking management (`/api/provider/bookings`, §9): list with filters, and the §6.4
/// transitions — approve/decline (from PendingApproval), complete (from Confirmed), cancel.
/// Owner-scoped; invalid transitions surface as 409 rather than mutating state.
/// </summary>
public static class ProviderBookingEndpoints
{
    public static void MapProviderBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/provider/bookings").RequireAuthorization();

        group.MapGet("/", async (
            string? filter, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var bookings = await svc.ListForProviderAsync(userId, filter, ct);
            return bookings is null
                ? Results.Problem(title: "Not a provider", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(bookings);
        });

        group.MapPost("/{id:guid}/approve", async (
            Guid id, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var (status, booking) = await svc.ApproveAsync(userId, id, ct);
            return ToResult(status, booking);
        });

        group.MapPost("/{id:guid}/decline", async (
            Guid id, CancelBookingRequest body, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var (status, booking) = await svc.DeclineAsync(userId, id, body.Reason, ct);
            return ToResult(status, booking);
        }).WithValidation<CancelBookingRequest>();

        group.MapPost("/{id:guid}/complete", async (
            Guid id, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var (status, booking) = await svc.CompleteAsync(userId, id, ct);
            return ToResult(status, booking);
        });

        group.MapPost("/{id:guid}/cancel", async (
            Guid id, CancelBookingRequest body, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var (status, booking) = await svc.CancelByProviderAsync(userId, id, body.Reason, ct);
            return ToResult(status, booking);
        }).WithValidation<CancelBookingRequest>();
    }

    private static IResult ToResult(BookingTransition status, BookingDto? booking) => status switch
    {
        BookingTransition.NotFound => Results.Problem(
            title: "Booking not found", statusCode: StatusCodes.Status404NotFound),
        BookingTransition.InvalidState => Results.Problem(
            title: "Invalid state for this action",
            detail: "The booking is not in a state that allows this transition.",
            statusCode: StatusCodes.Status409Conflict),
        _ => Results.Ok(booking)
    };
}
