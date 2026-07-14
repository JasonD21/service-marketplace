using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceMarketplace.Api.Catalog;
using ServiceMarketplace.Api.Identity;
using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Subscriptions;

public class ProviderSubscriptionConfiguration : IEntityTypeConfiguration<ProviderSubscription>
{
    public void Configure(EntityTypeBuilder<ProviderSubscription> b)
    {
        // 1:1 with the provider — the unique index on provider_id comes from WithOne().
        b.HasOne<ProviderProfile>()
            .WithOne()
            .HasForeignKey<ProviderSubscription>(x => x.ProviderId);
    }
}

public class CustomerMembershipConfiguration : IEntityTypeConfiguration<CustomerMembership>
{
    public void Configure(EntityTypeBuilder<CustomerMembership> b)
    {
        // At most one ACTIVE membership per (customer, provider).
        b.HasIndex(x => new { x.CustomerUserId, x.ProviderId })
            .IsUnique()
            .HasFilter("status = 'Active'");

        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CustomerUserId);
        b.HasOne<ProviderProfile>().WithMany().HasForeignKey(x => x.ProviderId);
        b.HasOne<MembershipPlan>().WithMany().HasForeignKey(x => x.MembershipPlanId);
    }
}

public class MembershipCreditLedgerConfiguration : IEntityTypeConfiguration<MembershipCreditLedger>
{
    public void Configure(EntityTypeBuilder<MembershipCreditLedger> b)
    {
        b.Property(x => x.PeriodKey).HasMaxLength(32);
        b.HasOne<CustomerMembership>().WithMany().HasForeignKey(x => x.CustomerMembershipId);
        // BookingId is a soft reference (set on redemptions) — no FK constraint.
    }
}
