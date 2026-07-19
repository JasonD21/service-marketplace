using Microsoft.EntityFrameworkCore;
using ServiceMarketplace.Api.Bookings;
using ServiceMarketplace.Api.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Infrastructure.Jobs;

/// <summary>
/// The §6.5 time-driven transitions, run by Hangfire: a request that was never approved expires,
/// and a delivered-but-unmarked booking auto-completes at slot end (where the Chunk 7 escrow
/// release will attach). Every method is idempotent — it re-checks state before acting — so
/// per-booking delayed jobs and the safety-net sweep can overlap freely.
/// </summary>
public sealed class BookingJobs(AppDbContext db, ILogger<BookingJobs> logger)
{
    /// <summary>PendingApproval → Expired, if still unapproved.</summary>
    public async Task ExpireRequestAsync(Guid bookingId)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking is null || booking.Status != BookingStatus.PendingApproval) return;

        booking.Status = BookingStatus.Expired;
        await db.SaveChangesAsync();
        logger.LogInformation("Booking {BookingId} expired (request never approved)", bookingId);
    }

    /// <summary>Confirmed → Completed at slot end, if the provider never marked delivery.</summary>
    public async Task AutoCompleteAsync(Guid bookingId)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);
        if (booking is null || booking.Status != BookingStatus.Confirmed) return;
        if (booking.EndUtc > DateTime.UtcNow) return; // rescheduled/early fire — the sweep catches it

        booking.Status = BookingStatus.Completed;
        booking.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        logger.LogInformation("Booking {BookingId} auto-completed at slot end", bookingId);
    }

    /// <summary>
    /// The periodic safety net: catches anything a per-booking job missed (cold instance, lost
    /// job). Batch-updates are idempotent by construction.
    /// </summary>
    public async Task SweepAsync()
    {
        var now = DateTime.UtcNow;
        var windowHours = await db.PlatformSettings
            .Select(s => s.RequestApprovalWindowHours).FirstOrDefaultAsync();
        var requestCutoff = now.AddHours(-Math.Max(windowHours, 0));

        var expired = await db.Bookings
            .Where(b => b.Status == BookingStatus.PendingApproval
                        && (b.CreatedAt <= requestCutoff || b.StartUtc <= now))
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BookingStatus.Expired));

        var completed = await db.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed && b.EndUtc <= now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Status, BookingStatus.Completed)
                .SetProperty(b => b.CompletedAt, now));

        if (expired + completed > 0)
            logger.LogInformation("Booking sweep: {Expired} expired, {Completed} auto-completed", expired, completed);
    }
}
