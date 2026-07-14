namespace ServiceMarketplace.Api.Availability;

/// <summary>A date-specific override on a provider's recurring availability. Persisted as a string.</summary>
public enum AvailabilityExceptionType
{
    /// <summary>Removes availability on the date (the whole day if no time range is given).</summary>
    Blackout,

    /// <summary>Adds a one-off bookable window on the date.</summary>
    ExtraWindow
}
