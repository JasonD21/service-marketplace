using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceMarketplace.Api.Providers;

namespace ServiceMarketplace.Api.Availability;

public class AvailabilityRuleConfiguration : IEntityTypeConfiguration<AvailabilityRule>
{
    public void Configure(EntityTypeBuilder<AvailabilityRule> b)
    {
        b.Property(x => x.TimeZone).HasMaxLength(64);
        b.HasOne<ProviderProfile>().WithMany().HasForeignKey(x => x.ProviderId);
    }
}

public class AvailabilityExceptionConfiguration : IEntityTypeConfiguration<AvailabilityException>
{
    public void Configure(EntityTypeBuilder<AvailabilityException> b)
    {
        b.Property(x => x.Reason).HasMaxLength(200);
        b.HasIndex(x => new { x.ProviderId, x.Date }); // exceptions for a provider over a date range
        b.HasOne<ProviderProfile>().WithMany().HasForeignKey(x => x.ProviderId);
    }
}
