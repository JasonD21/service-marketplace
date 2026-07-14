using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ServiceMarketplace.Api.Availability;
using ServiceMarketplace.Api.Bookings;
using ServiceMarketplace.Api.Catalog;
using ServiceMarketplace.Api.Common;
using ServiceMarketplace.Api.Identity;
using ServiceMarketplace.Api.Platform;
using ServiceMarketplace.Api.Providers;
using ServiceMarketplace.Api.Reviews;
using ServiceMarketplace.Api.Subscriptions;

namespace ServiceMarketplace.Api.Infrastructure.Persistence;

/// <summary>
/// The EF Core context. Inherits <see cref="IdentityUserContext{TUser, TKey}"/> — no role tables,
/// since roles come from domain state (decision 1). snake_case naming (configured on the options)
/// plus string-stored enums make the schema line up with the raw-SQL exclusion constraint (§6.3)
/// added in the InitialCreate migration.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<ApplicationUser, Guid>(options)
{
    public DbSet<MagicLinkToken> MagicLinkTokens => Set<MagicLinkToken>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<ProviderProfile> ProviderProfiles => Set<ProviderProfile>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<AvailabilityRule> AvailabilityRules => Set<AvailabilityRule>();
    public DbSet<AvailabilityException> AvailabilityExceptions => Set<AvailabilityException>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ProviderSubscription> ProviderSubscriptions => Set<ProviderSubscription>();
    public DbSet<CustomerMembership> CustomerMemberships => Set<CustomerMembership>();
    public DbSet<MembershipCreditLedger> MembershipCreditLedger => Set<MembershipCreditLedger>();
    public DbSet<PlatformSettings> PlatformSettings => Set<PlatformSettings>();
    public DbSet<ProcessedWebhookEvent> ProcessedWebhookEvents => Set<ProcessedWebhookEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Identity ships its tables with explicit PascalCase names (AspNetUsers, …) that the
        // snake_case convention leaves alone. Rename them for a consistent schema (no role tables
        // exist — IdentityUserContext, decision 1).
        modelBuilder.Entity<ApplicationUser>().ToTable("users");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // House style: store every enum as its string name. This is also what the exclusion
            // constraint's `WHERE status IN ('PendingApproval','Confirmed')` compares against.
            foreach (var property in entityType.GetProperties())
            {
                var underlying = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (underlying.IsEnum && property.GetValueConverter() is null)
                {
                    var converter = (ValueConverter)Activator.CreateInstance(
                        typeof(EnumToStringConverter<>).MakeGenericType(underlying))!;
                    property.SetValueConverter(converter);
                }
            }

            // No accidental cascade deletes among our financial/audit rows (decision 5).
            // Identity's own child FKs (claims/logins/tokens) keep their default cascade.
            foreach (var fk in entityType.GetForeignKeys())
            {
                if (fk.DeclaringEntityType.ClrType.Namespace?.StartsWith("ServiceMarketplace") == true)
                    fk.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyTimestamps()
    {
        foreach (var entry in ChangeTracker.Entries<IUpdatable>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
    }
}
