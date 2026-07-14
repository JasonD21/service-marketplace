namespace ServiceMarketplace.Api.Availability;

/// <summary>
/// A recurring weekly availability window in the provider's IANA timezone (§6.6). These are the
/// source of truth for slot generation — there is no materialized slot table (decision 2). Hard-
/// deletes freely: bookings snapshot their own times, so nothing dangles.
/// </summary>
public class AvailabilityRule
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ProviderId { get; set; }

    public DayOfWeek DayOfWeek { get; set; }

    /// <summary>Wall-clock window start, expressed in <see cref="TimeZone"/>.</summary>
    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    /// <summary>IANA timezone id (e.g. "America/New_York") the times are expressed in.</summary>
    public required string TimeZone { get; set; }

    public bool IsActive { get; set; } = true;
}
