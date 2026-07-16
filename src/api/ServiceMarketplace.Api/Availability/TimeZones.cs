using NodaTime;

namespace ServiceMarketplace.Api.Availability;

/// <summary>
/// IANA timezone validation against NodaTime's tz database — the same source the slot generator
/// resolves against (§6.6), so a timezone accepted at write time always resolves at read time.
/// </summary>
public static class TimeZones
{
    public static bool IsValid(string? ianaId) =>
        !string.IsNullOrWhiteSpace(ianaId) && DateTimeZoneProviders.Tzdb.GetZoneOrNull(ianaId) is not null;
}
