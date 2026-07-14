using ServiceMarketplace.Api.Common;
using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Catalog;

/// <summary>
/// A bookable service offered by a provider. Soft-deletes via <see cref="IsActive"/> so
/// historical bookings keep a live reference (financial-retention rule).
/// </summary>
public class Service : IUpdatable
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ProviderId { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public string? Category { get; set; }

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public string Currency { get; set; } = "USD";

    /// <summary>Per-service; seeded from the provider's default at creation time.</summary>
    public BookingMode BookingMode { get; set; } = BookingMode.Instant;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
