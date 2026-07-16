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
        b.Property(x => x.PaystackRecipientCode).HasMaxLength(100);
        b.Property(x => x.BankCode).HasMaxLength(20);
        b.Property(x => x.BankName).HasMaxLength(100);
        b.Property(x => x.AccountNumberLast4).HasMaxLength(4);
        b.Property(x => x.AccountName).HasMaxLength(200);
        b.HasIndex(x => x.Category); // discovery filtering

        // Computed convenience flag — not a column.
        b.Ignore(x => x.IsPayoutReady);

        // 1:1 with the user — the unique index on user_id comes from WithOne().
        b.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<ProviderProfile>(x => x.UserId);
    }
}
