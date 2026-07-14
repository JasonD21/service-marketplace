namespace ServiceMarketplace.Api.Availability;

/// <summary>
/// A date-specific override: a blackout removes slots, an extra window adds them (§6.7). Times
/// are in the same provider timezone as the recurring rules; null times on a blackout mean the
/// whole day. Hard-deletes freely.
/// </summary>
public class AvailabilityException
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ProviderId { get; set; }

    public DateOnly Date { get; set; }

    public AvailabilityExceptionType Type { get; set; }

    /// <summary>Null on a whole-day blackout; set for a partial blackout or an extra window.</summary>
    public TimeOnly? StartTime { get; set; }

    public TimeOnly? EndTime { get; set; }

    public string? Reason { get; set; }
}
