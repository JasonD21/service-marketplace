using NodaTime;

namespace ServiceMarketplace.Api.Availability;

/// <summary>
/// Computes bookable slots from availability rules + exceptions, minus existing occupancy (§6.2).
/// Pure and deterministic — all I/O happens in the caller. Wall-clock windows are resolved to UTC
/// instants in their IANA zone via NodaTime (DST-correct, §6.6): a rule near a DST boundary lands
/// on the right instant, and skipped/ambiguous local times resolve leniently rather than throwing.
/// </summary>
public static class SlotGenerator
{
    public static IReadOnlyList<SlotDto> Generate(int durationMinutes, IReadOnlyList<AvailabilityRule> rules, IReadOnlyList<AvailabilityException> exceptions,
        IReadOnlyList<(DateTime StartUtc, DateTime EndUtc)> activeBookings, DateOnly fromDate, DateOnly toDate, DateTime nowUtc, int minLeadMinutes,
        int maxHorizonDays)
    {
        var duration = Duration.FromMinutes(durationMinutes);
        var now = Instant.FromDateTimeUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc));
        var earliest = now + Duration.FromMinutes(minLeadMinutes);
        var horizonEnd = now + Duration.FromDays(maxHorizonDays);

        // Exceptions carry no timezone of their own — they resolve in the provider's zone, taken
        // from the rules (a provider operates in a single zone in practice).
        var providerZone = ResolveZone(rules.Select(r => r.TimeZone).FirstOrDefault());

        // Occupancy that removes overlapping slots: blackouts (§6.7) + existing active bookings.
        var blocked = new List<(Instant Start, Instant End)>();
        foreach (var ex in exceptions.Where(e => e.Type == AvailabilityExceptionType.Blackout))
        {
            if (ex.StartTime is null || ex.EndTime is null)
            {
                var day = LocalDateFrom(ex.Date);
                blocked.Add((providerZone.AtStartOfDay(day).ToInstant(),
                             providerZone.AtStartOfDay(day.PlusDays(1)).ToInstant()));
            }
            else
            {
                blocked.Add(ToInterval(ex.Date, ex.StartTime.Value, ex.EndTime.Value, providerZone));
            }
        }
        foreach (var (startUtc, endUtc) in activeBookings)
            blocked.Add((Instant.FromDateTimeUtc(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc)),
                         Instant.FromDateTimeUtc(DateTime.SpecifyKind(endUtc, DateTimeKind.Utc))));

        var starts = new SortedSet<Instant>();
        for (var date = fromDate; date <= toDate; date = date.AddDays(1))
        {
            // Windows for this date: matching recurring rules (each in its own zone) + extra windows.
            var windows = new List<(Instant Start, Instant End)>();
            foreach (var rule in rules.Where(r => r.IsActive && r.DayOfWeek == date.DayOfWeek))
                windows.Add(ToInterval(date, rule.StartTime, rule.EndTime, ResolveZone(rule.TimeZone)));
            foreach (var ex in exceptions.Where(e =>
                         e.Type == AvailabilityExceptionType.ExtraWindow && e.Date == date &&
                         e.StartTime is not null && e.EndTime is not null))
                windows.Add(ToInterval(date, ex.StartTime!.Value, ex.EndTime!.Value, providerZone));

            foreach (var window in windows)
            {
                // Tile from the window start (§6.2); drop slots that are too soon, past the horizon,
                // or overlap blocked occupancy. A window shorter than the duration yields nothing.
                for (var slotStart = window.Start; slotStart + duration <= window.End; slotStart += duration)
                {
                    if (slotStart < earliest || slotStart > horizonEnd) continue;
                    if (Overlaps(blocked, slotStart, slotStart + duration)) continue;
                    starts.Add(slotStart);
                }
            }
        }

        return starts.Select(s => new SlotDto(s.ToDateTimeUtc(), (s + duration).ToDateTimeUtc())).ToList();
    }

    private static (Instant Start, Instant End) ToInterval(DateOnly date, TimeOnly start, TimeOnly end, DateTimeZone zone)
    {
        var day = LocalDateFrom(date);
        return (zone.AtLeniently(day.At(LocalTimeFrom(start))).ToInstant(),
                zone.AtLeniently(day.At(LocalTimeFrom(end))).ToInstant());
    }

    private static bool Overlaps(List<(Instant Start, Instant End)> blocked, Instant start, Instant end) =>
        blocked.Any(b => start < b.End && end > b.Start);

    private static DateTimeZone ResolveZone(string? ianaId) =>
        (ianaId is not null ? DateTimeZoneProviders.Tzdb.GetZoneOrNull(ianaId) : null) ?? DateTimeZone.Utc;

    private static LocalDate LocalDateFrom(DateOnly d) => new(d.Year, d.Month, d.Day);
    private static LocalTime LocalTimeFrom(TimeOnly t) => new(t.Hour, t.Minute, t.Second);
}
