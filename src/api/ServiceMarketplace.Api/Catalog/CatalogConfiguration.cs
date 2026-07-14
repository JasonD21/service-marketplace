using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Catalog;

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> b)
    {
        b.Property(x => x.Title).HasMaxLength(200);
        b.Property(x => x.Category).HasMaxLength(100);
        b.Property(x => x.Currency).HasMaxLength(3);
        b.HasOne<ProviderProfile>().WithMany().HasForeignKey(x => x.ProviderId);
    }
}

public class MembershipPlanConfiguration : IEntityTypeConfiguration<MembershipPlan>
{
    public void Configure(EntityTypeBuilder<MembershipPlan> b)
    {
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Currency).HasMaxLength(3);
        b.Property(x => x.AppliesToCategory).HasMaxLength(100);
        // AppliesToServiceIds maps to a native uuid[] (Npgsql default) — no join table, typed.
        b.HasOne<ProviderProfile>().WithMany().HasForeignKey(x => x.ProviderId);
    }
}
