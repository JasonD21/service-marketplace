using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceMarketplace.Api.Identity;

namespace ServiceMarketplace.Api.Providers;

public class ProviderProfileConfiguration : IEntityTypeConfiguration<ProviderProfile>
{
    public void Configure(EntityTypeBuilder<ProviderProfile> b)
    {
        b.Property(x => x.DisplayName).HasMaxLength(200);
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.Location).HasMaxLength(200);
        b.HasIndex(x => x.Category); // discovery filtering

        // 1:1 with the user — the unique index on user_id comes from WithOne().
        b.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<ProviderProfile>(x => x.UserId);
    }
}
