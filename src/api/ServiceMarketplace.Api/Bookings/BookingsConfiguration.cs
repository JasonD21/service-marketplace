using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceMarketplace.Api.Catalog;
using ServiceMarketplace.Api.Identity;
using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Bookings;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> b)
    {
        b.Property(x => x.Currency).HasMaxLength(3);
        b.Property(x => x.CustomerNote).HasMaxLength(500);

        // Constraint-critical: tstzrange(start_utc, end_utc) in §6.3 requires timestamptz.
        b.Property(x => x.StartUtc).HasColumnType("timestamp with time zone");
        b.Property(x => x.EndUtc).HasColumnType("timestamp with time zone");

        b.HasIndex(x => new { x.ProviderId, x.StartUtc }); // slot/overlap lookups

        b.HasOne<ProviderProfile>().WithMany().HasForeignKey(x => x.ProviderId);
        b.HasOne<Service>().WithMany().HasForeignKey(x => x.ServiceId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CustomerUserId);

        // The no_overlapping_active_bookings EXCLUDE constraint is added via raw SQL in the
        // InitialCreate migration — EF Core can't model exclusion constraints.
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.Property(x => x.Currency).HasMaxLength(3);
        b.HasIndex(x => x.StripePaymentIntentId);

        // 1:1 with the booking — the unique index on booking_id comes from WithOne().
        b.HasOne<Booking>().WithOne().HasForeignKey<Payment>(x => x.BookingId);
    }
}
