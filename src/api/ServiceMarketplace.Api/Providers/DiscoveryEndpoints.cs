using ServiceMarketplace.Api.Common;

namespace ServiceMarketplace.Api.Providers;

/// <summary>
/// Public, anonymous discovery (§9): browse/search, provider + service detail, and live
/// availability. No auth — CORS allows the Pages origin. The client never sends its own ids here.
/// </summary>
public static class DiscoveryEndpoints
{
    public static void MapDiscoveryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/providers", async (
            string? category, string? q, int? limit, int? offset, DiscoveryService svc, CancellationToken ct) =>
        {
            var (l, o) = Pagination.Clamp(limit, offset);
            return Results.Ok(await svc.BrowseAsync(category, q, l, o, ct));
        });

        app.MapGet("/api/providers/{id:guid}", async (Guid id, DiscoveryService svc, CancellationToken ct) =>
        {
            var provider = await svc.GetProviderAsync(id, ct);
            return provider is null
                ? Results.Problem(title: "Provider not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(provider);
        });

        app.MapGet("/api/providers/{id:guid}/services", async (Guid id, DiscoveryService svc, CancellationToken ct) =>
        {
            var services = await svc.GetProviderServicesAsync(id, ct);
            return services is null
                ? Results.Problem(title: "Provider not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(services);
        });

        // The §6 slot generator. serviceId is required (slots are service-duration-specific).
        app.MapGet("/api/providers/{id:guid}/availability", async (
            Guid id, Guid serviceId, DateOnly? from, DateOnly? to, DiscoveryService svc, CancellationToken ct) =>
        {
            var fromDate = from ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var toDate = to ?? fromDate.AddDays(14);
            var slots = await svc.GetAvailabilityAsync(id, serviceId, fromDate, toDate, ct);
            return slots is null
                ? Results.Problem(title: "Service not found", statusCode: StatusCodes.Status404NotFound)
                : Results.Ok(slots);
        });
    }
}
