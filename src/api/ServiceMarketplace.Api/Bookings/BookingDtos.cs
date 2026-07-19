using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Bookings;

// ── Requests ──────────────────────────────────────────────────────────────────
/// <summary>Book a slot. <see cref="StartUtc"/> must match a currently-generated slot for the
/// service — the server recomputes and never trusts the client's time beyond equality.</summary>
public sealed record CreateBookingRequest(Guid ServiceId, DateTime StartUtc, string? CustomerNote);

public sealed record CancelBookingRequest(string? Reason);

// ── Response ──────────────────────────────────────────────────────────────────
/// <summary>A booking as either side sees it. Names are denormalized for display; money fields are
/// the snapshots (§4) — no live joins to price.</summary>
public sealed record BookingDto(
    Guid Id,
    Guid ServiceId,
    string ServiceTitle,
    Guid ProviderId,
    string ProviderName,
    DateTime StartUtc,
    DateTime EndUtc,
    BookingStatus Status,
    BookingMode BookingMode,
    PaymentMode PaymentMode,
    decimal Price,
    string Currency,
    string? CustomerNote,
    string? CancellationReason,
    DateTime CreatedAt);
