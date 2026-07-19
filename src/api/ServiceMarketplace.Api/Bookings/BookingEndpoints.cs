using System.Security.Claims;
using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Bookings;

/// <summary>
/// Customer booking surface (`/api/bookings`, §9): book a slot, list/read own bookings, cancel
/// under policy. Owner-scoped by the token's <c>sub</c>; a non-owned id reads as 404.
/// </summary>
public static class BookingEndpoints
{
    public static void MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/bookings").RequireAuthorization();

        group.MapPost("/", async (
            CreateBookingRequest body, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var (status, booking) = await svc.CreateAsync(userId, body, ct);
            return status switch
            {
                BookingCreateStatus.ServiceNotFound => Results.Problem(
                    title: "Service not found", statusCode: StatusCodes.Status404NotFound),
                BookingCreateStatus.OwnService => Results.Problem(
                    title: "That's your own service",
                    detail: "Providers can't book their own services.",
                    statusCode: StatusCodes.Status400BadRequest),
                BookingCreateStatus.SlotTaken => Results.Problem(
                    title: "Slot no longer available",
                    detail: "That time was just taken or has changed. Pick another slot.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Created($"/api/bookings/{booking!.Id}", booking)
            };
        }).WithValidation<CreateBookingRequest>();

        group.MapGet("/", async (ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            return Results.Ok(await svc.ListMineAsync(userId, ct));
        });

        group.MapGet("/{id:guid}", async (
            Guid id, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var booking = await svc.GetMineAsync(userId, id, ct);
            return booking is null
                ? Results.Problem(title: "Booking not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(booking);
        });

        group.MapPost("/{id:guid}/cancel", async (
            Guid id, CancelBookingRequest body, ClaimsPrincipal user, BookingService svc, CancellationToken ct) =>
        {
            if (user.GetUserId() is not { } userId) return Results.Unauthorized();
            var (booking, refundEligible) = await svc.CancelByCustomerAsync(userId, id, body.Reason, ct);
            return booking is null
                ? Results.Problem(
                    title: "Cannot cancel",
                    detail: "The booking doesn't exist, already ended, or is not in a cancellable state.",
                    statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(new { booking, refundEligible });
        }).WithValidation<CancelBookingRequest>();
    }
}
