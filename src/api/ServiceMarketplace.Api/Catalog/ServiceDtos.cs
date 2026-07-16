using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Catalog;

// ── Requests ──────────────────────────────────────────────────────────────────
/// <summary>Create a service. <see cref="BookingMode"/> is optional — defaults to the provider's.</summary>
public sealed record CreateServiceRequest(
    string Title,
    string? Description,
    string? Category,
    int DurationMinutes,
    decimal Price,
    BookingMode? BookingMode);

public sealed record UpdateServiceRequest(
    string Title,
    string? Description,
    string? Category,
    int DurationMinutes,
    decimal Price,
    BookingMode BookingMode,
    bool IsActive);

// ── Response ──────────────────────────────────────────────────────────────────
public sealed record ServiceDto(
    Guid Id,
    Guid ProviderId,
    string Title,
    string? Description,
    string? Category,
    int DurationMinutes,
    decimal Price,
    string Currency,
    BookingMode BookingMode,
    bool IsActive);
