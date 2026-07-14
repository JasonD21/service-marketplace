using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceMarketplace.Api.Bookings;
using ServiceMarketplace.Api.Identity;
using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Reviews;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> b)
    {
        b.Property(x => x.Text).HasMaxLength(2000);

        // One review per booking — the unique index on booking_id comes from WithOne().
        b.HasOne<Booking>().WithOne().HasForeignKey<Review>(x => x.BookingId);
        b.HasOne<ProviderProfile>().WithMany().HasForeignKey(x => x.ProviderId);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CustomerUserId);
    }
}
