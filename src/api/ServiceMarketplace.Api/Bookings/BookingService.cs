using Hangfire;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ServiceMarketplace.Api.Infrastructure.Jobs;
using ServiceMarketplace.Api.Infrastructure.Persistence;
using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Bookings;

/// <summary>Outcome of a provider-side state transition.</summary>
public enum BookingTransition
{
    Ok,
    NotFound,

    /// <summary>The booking exists but isn't in a state the transition allows (§6.4 guards).</summary>
    InvalidState
}

/// <summary>Outcome of a booking attempt.</summary>
public enum BookingCreateStatus
{
    Ok,
    ServiceNotFound,

    /// <summary>A provider can't book their own service.</summary>
    OwnService,

    /// <summary>The requested start isn't an open slot (stale UI, or lost the race — §6.3).</summary>
    SlotTaken
}

/// <summary>
/// The customer side of the §6.4 booking state machine, money stubbed (Chunk 6): create commits the
/// row directly with no charge; Chunk 7 inserts the Paystack collect step in front. The requested
/// slot is re-validated against the live §6.2 generator, and the exclusion constraint remains the
/// final authority on races — a 23P01 surfaces as <see cref="BookingCreateStatus.SlotTaken"/>.
/// </summary>
public sealed class BookingService(AppDbContext db, DiscoveryService discovery, IBackgroundJobClient jobs)
{
    public async Task<(BookingCreateStatus Status, BookingDto? Booking)> CreateAsync(
        Guid customerUserId, CreateBookingRequest request, CancellationToken ct)
    {
        var startUtc = NormalizeUtc(request.StartUtc);

        var service = await db.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId && s.IsActive, ct);
        if (service is null) return (BookingCreateStatus.ServiceNotFound, null);

        // Bookable only from an Active, payout-ready provider (§5.3 receiving gate).
        var provider = await db.ProviderProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == service.ProviderId
                                      && p.Status == ProviderStatus.Active
                                      && p.PaystackRecipientCode != null, ct);
        if (provider is null) return (BookingCreateStatus.ServiceNotFound, null);
        if (provider.UserId == customerUserId) return (BookingCreateStatus.OwnService, null);

        // Re-validate against the live generator (±1 day around the UTC date covers provider-zone
        // date boundaries). Never trust the client's instant beyond exact membership.
        var slotDate = DateOnly.FromDateTime(startUtc);
        var slots = await discovery.GetAvailabilityAsync(
            provider.Id, service.Id, slotDate.AddDays(-1), slotDate.AddDays(1), ct) ?? [];
        if (!slots.Any(s => s.StartUtc == startUtc))
            return (BookingCreateStatus.SlotTaken, null);

        var booking = new Booking
        {
            CustomerUserId = customerUserId,
            ProviderId = provider.Id,
            ServiceId = service.Id,
            StartUtc = startUtc,
            EndUtc = startUtc.AddMinutes(service.DurationMinutes),
            Status = service.BookingMode == BookingMode.Instant
                ? BookingStatus.Confirmed
                : BookingStatus.PendingApproval,
            BookingMode = service.BookingMode,
            PaymentMode = PaymentMode.PerBooking,   // money stubbed — Paystack collect lands in Chunk 7
            PriceSnapshot = service.Price,
            Currency = service.Currency,
            CustomerNote = request.CustomerNote?.Trim()
        };
        if (booking.Status == BookingStatus.Confirmed)
            booking.ConfirmedAt = DateTime.UtcNow;

        db.Bookings.Add(booking);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException { SqlState: "23P01" })
        {
            // Lost the race — the exclusion constraint is the authority (§6.3).
            return (BookingCreateStatus.SlotTaken, null);
        }

        // §6.5 timers. A request expires at min(now + approval window, slot start); every booking
        // gets an auto-complete at slot end (idempotent — the job re-checks state; the sweep is
        // the safety net for anything missed).
        if (booking.Status == BookingStatus.PendingApproval)
        {
            var windowHours = await db.PlatformSettings
                .Select(s => s.RequestApprovalWindowHours).FirstOrDefaultAsync(ct);
            var expireAtUtc = DateTime.UtcNow.AddHours(Math.Max(windowHours, 0));
            if (booking.StartUtc < expireAtUtc) expireAtUtc = booking.StartUtc;
            jobs.Schedule<BookingJobs>(j => j.ExpireRequestAsync(booking.Id),
                new DateTimeOffset(expireAtUtc, TimeSpan.Zero));
        }
        jobs.Schedule<BookingJobs>(j => j.AutoCompleteAsync(booking.Id),
            new DateTimeOffset(booking.EndUtc, TimeSpan.Zero));

        return (BookingCreateStatus.Ok, ToDto(booking, service.Title, provider.DisplayName));
    }

    public Task<List<BookingDto>> ListMineAsync(Guid customerUserId, CancellationToken ct) =>
        // Order BEFORE projecting — EF can't compose operators after a constructor projection.
        ProjectDtos(db.Bookings.AsNoTracking()
                .Where(b => b.CustomerUserId == customerUserId)
                .OrderByDescending(b => b.StartUtc))
            .ToListAsync(ct);

    public Task<BookingDto?> GetMineAsync(Guid customerUserId, Guid id, CancellationToken ct) =>
        ProjectDtos(db.Bookings.AsNoTracking()
                .Where(b => b.Id == id && b.CustomerUserId == customerUserId))
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Customer cancel under the 24h policy (§6.4). Allowed from PendingApproval/Confirmed before
    /// the slot starts; the returned flag says whether the cancel fell inside the free-cancellation
    /// window (drives the refund in Chunk 7 — informational while money is stubbed).
    /// </summary>
    public async Task<(BookingDto? Booking, bool RefundEligible)> CancelByCustomerAsync(
        Guid customerUserId, Guid id, string? reason, CancellationToken ct)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(
            b => b.Id == id && b.CustomerUserId == customerUserId, ct);
        if (booking is null) return (null, false);

        var now = DateTime.UtcNow;
        var cancellable = booking.Status is BookingStatus.PendingApproval or BookingStatus.Confirmed
                          && booking.StartUtc > now;
        if (!cancellable) return (null, false);

        var windowHours = await db.PlatformSettings
            .Select(s => s.CancellationWindowHours).FirstOrDefaultAsync(ct);
        var refundEligible = booking.StartUtc - now >= TimeSpan.FromHours(windowHours);

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = now;
        booking.CancellationReason = reason?.Trim();
        await db.SaveChangesAsync(ct);

        var dto = await ProjectDtos(db.Bookings.AsNoTracking().Where(b => b.Id == id)).FirstAsync(ct);
        return (dto, refundEligible);
    }

    // ── Provider side (§6.4 transitions; owner-scoped by the caller's provider profile) ────────

    /// <summary>The provider's bookings; <paramref name="filter"/>: pending | upcoming | past | all.</summary>
    public async Task<List<BookingDto>?> ListForProviderAsync(Guid userId, string? filter, CancellationToken ct)
    {
        if (await ProviderIdOf(userId, ct) is not { } providerId) return null;

        var now = DateTime.UtcNow;
        var query = db.Bookings.AsNoTracking().Where(b => b.ProviderId == providerId);
        query = filter switch
        {
            "pending" => query.Where(b => b.Status == BookingStatus.PendingApproval),
            "upcoming" => query.Where(b => b.Status == BookingStatus.Confirmed && b.EndUtc > now),
            "past" => query.Where(b => b.Status == BookingStatus.Completed
                                       || (b.Status == BookingStatus.Confirmed && b.EndUtc <= now)),
            _ => query
        };
        return await ProjectDtos(query.OrderBy(b => b.StartUtc)).ToListAsync(ct);
    }

    public Task<(BookingTransition, BookingDto?)> ApproveAsync(Guid userId, Guid id, CancellationToken ct) =>
        TransitionAsync(userId, id, from: [BookingStatus.PendingApproval], apply: b =>
        {
            b.Status = BookingStatus.Confirmed;
            b.ConfirmedAt = DateTime.UtcNow;
        }, ct);

    public Task<(BookingTransition, BookingDto?)> DeclineAsync(Guid userId, Guid id, string? reason, CancellationToken ct) =>
        TransitionAsync(userId, id, from: [BookingStatus.PendingApproval], apply: b =>
        {
            b.Status = BookingStatus.Declined;
            b.CancellationReason = reason?.Trim();
        }, ct);

    /// <summary>Mark delivered — the escrow release attaches here in Chunk 7.</summary>
    public Task<(BookingTransition, BookingDto?)> CompleteAsync(Guid userId, Guid id, CancellationToken ct) =>
        TransitionAsync(userId, id, from: [BookingStatus.Confirmed], apply: b =>
        {
            b.Status = BookingStatus.Completed;
            b.CompletedAt = DateTime.UtcNow;
        }, ct);

    public Task<(BookingTransition, BookingDto?)> CancelByProviderAsync(Guid userId, Guid id, string? reason, CancellationToken ct) =>
        TransitionAsync(userId, id,
            from: [BookingStatus.PendingApproval, BookingStatus.Confirmed],
            apply: b =>
            {
                b.Status = BookingStatus.Cancelled;
                b.CancelledAt = DateTime.UtcNow;
                b.CancellationReason = reason?.Trim();
            }, ct,
            extraGuard: b => b.StartUtc > DateTime.UtcNow);

    private async Task<(BookingTransition, BookingDto?)> TransitionAsync(
        Guid userId, Guid id, BookingStatus[] from, Action<Booking> apply, CancellationToken ct,
        Func<Booking, bool>? extraGuard = null)
    {
        if (await ProviderIdOf(userId, ct) is not { } providerId)
            return (BookingTransition.NotFound, null);
        var booking = await db.Bookings.FirstOrDefaultAsync(
            b => b.Id == id && b.ProviderId == providerId, ct);
        if (booking is null) return (BookingTransition.NotFound, null);
        if (!from.Contains(booking.Status) || (extraGuard is not null && !extraGuard(booking)))
            return (BookingTransition.InvalidState, null);

        apply(booking);
        await db.SaveChangesAsync(ct);
        var dto = await ProjectDtos(db.Bookings.AsNoTracking().Where(b => b.Id == id)).FirstAsync(ct);
        return (BookingTransition.Ok, dto);
    }

    private Task<Guid?> ProviderIdOf(Guid userId, CancellationToken ct) =>
        db.ProviderProfiles.Where(p => p.UserId == userId).Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);

    // ── Shared projection/mapping (also used by the provider side) ─────────────────────────────
    internal IQueryable<BookingDto> ProjectDtos(IQueryable<Booking> query) =>
        from b in query
        join s in db.Services on b.ServiceId equals s.Id
        join p in db.ProviderProfiles on b.ProviderId equals p.Id
        select new BookingDto(
            b.Id, b.ServiceId, s.Title, b.ProviderId, p.DisplayName, b.StartUtc, b.EndUtc,
            b.Status, b.BookingMode, b.PaymentMode, b.PriceSnapshot, b.Currency,
            b.CustomerNote, b.CancellationReason, b.CreatedAt);

    internal static BookingDto ToDto(Booking b, string serviceTitle, string providerName) => new(
        b.Id, b.ServiceId, serviceTitle, b.ProviderId, providerName, b.StartUtc, b.EndUtc,
        b.Status, b.BookingMode, b.PaymentMode, b.PriceSnapshot, b.Currency,
        b.CustomerNote, b.CancellationReason, b.CreatedAt);

    /// <summary>JSON without an offset binds as Unspecified — treat it as UTC (the API contract).</summary>
    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value.ToUniversalTime()
    };
}
