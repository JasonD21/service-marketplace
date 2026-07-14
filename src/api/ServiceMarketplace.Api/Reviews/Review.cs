namespace ServiceMarketplace.Api.Reviews;

/// <summary>
/// A customer's review of a completed booking — one per booking (unique). <see cref="ProviderId"/>
/// is denormalized to drive the provider's aggregate rating. Moderated by hiding
/// (<see cref="IsHidden"/>), never deleted.
/// </summary>
public class Review
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid BookingId { get; set; }

    public Guid CustomerUserId { get; set; }

    /// <summary>Denormalized from the booking for the provider's rating aggregate.</summary>
    public Guid ProviderId { get; set; }

    /// <summary>1–5.</summary>
    public int Rating { get; set; }

    public string? Text { get; set; }

    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
