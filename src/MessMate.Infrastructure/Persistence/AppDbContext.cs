using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Infrastructure.Files;
using MessMate.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence;

/// <summary>
/// The EF Core database context: the single gateway between the domain entities
/// and the PostgreSQL database.
/// </summary>
/// <remarks>
/// Inherits from <see cref="IdentityUserContext{TUser, TKey}"/> (not the plain
/// Identity context with roles) because mess-level roles (Member/Manager) are a
/// Domain concept scoped to one mess, not a global Identity role — see
/// <c>MessMember.Role</c>. This still gives us the standard Identity user,
/// claim, login and token tables for free.
/// </remarks>
/// <param name="options">Connection and provider settings, supplied by dependency injection.</param>
/// <param name="timeProvider">Source of the current time; replaceable in tests.</param>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, TimeProvider timeProvider)
    : IdentityUserContext<ApplicationUser, Guid>(options)
{
    /// <summary>Name of the database collation that treats "Rice" and "rice" as the same text.</summary>
    internal const string CaseInsensitive = "case_insensitive";

    /// <summary>All messes.</summary>
    public DbSet<Mess> Messes => Set<Mess>();

    /// <summary>All memberships (person ↔ mess).</summary>
    public DbSet<MessMember> MessMembers => Set<MessMember>();

    /// <summary>Personal profiles of users.</summary>
    public DbSet<MemberProfile> MemberProfiles => Set<MemberProfile>();

    /// <summary>Uploaded identity documents (NID, birth certificate, job and student ID cards).</summary>
    public DbSet<MemberDocument> MemberDocuments => Set<MemberDocument>();

    /// <summary>The bytes of uploaded files.</summary>
    internal DbSet<StoredFile> StoredFiles => Set<StoredFile>();

    /// <summary>Every published version of every mess's rules.</summary>
    public DbSet<MessRules> MessRulesVersions => Set<MessRules>();

    /// <summary>Records of members accepting rules versions.</summary>
    public DbSet<RuleAcceptance> RuleAcceptances => Set<RuleAcceptance>();

    /// <summary>Members' requests to change their personal details, decided by the Manager.</summary>
    public DbSet<ProfileChangeRequest> ProfileChangeRequests => Set<ProfileChangeRequest>();

    /// <summary>People asking to join a mess, decided by its Manager.</summary>
    public DbSet<JoinRequest> JoinRequests => Set<JoinRequest>();

    /// <summary>Months of each mess (open or closed).</summary>
    public DbSet<MonthPeriod> MonthPeriods => Set<MonthPeriod>();

    /// <summary>Days where a member's meals differ from the default.</summary>
    public DbSet<MealEntry> MealEntries => Set<MealEntry>();

    /// <summary>Edit-permission requests and grants.</summary>
    public DbSet<EditPermission> EditPermissions => Set<EditPermission>();

    /// <summary>Each mess's bazar item catalog.</summary>
    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();

    /// <summary>Bazar (shopping) entries.</summary>
    public DbSet<BazarEntry> BazarEntries => Set<BazarEntry>();

    /// <summary>Lines of bazar entries.</summary>
    public DbSet<BazarLine> BazarLines => Set<BazarLine>();

    /// <summary>Meal-fund deposits.</summary>
    public DbSet<Deposit> Deposits => Set<Deposit>();

    /// <summary>Shared bills (electricity, gas, cook, ...).</summary>
    public DbSet<Bill> Bills => Set<Bill>();

    /// <summary>Custom (fixed) shares of bills.</summary>
    public DbSet<BillShare> BillShares => Set<BillShare>();

    /// <summary>Payments members made towards their rent and bills.</summary>
    public DbSet<BillPayment> BillPayments => Set<BillPayment>();

    /// <summary>The append-only change history.</summary>
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    /// <inheritdoc />
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <inheritdoc />
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configures ASP.NET Identity's own tables (AspNetUsers, AspNetUserClaims, etc.) first.
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasCollation(CaseInsensitive, locale: "und-u-ks-level2", provider: "icu", deterministic: false);

        // Picks up every IEntityTypeConfiguration class in this project (see Configurations folder),
        // so each entity's table setup lives in its own small file.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Why: entities create their own Guid ids in code. Telling EF the database never
        // generates them lets EF recognise new child entities (e.g. a new member added to a
        // loaded mess) as inserts instead of updates.
        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType));

        foreach (var entityType in entityTypes)
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property(nameof(BaseEntity.Id))
                .ValueGeneratedNever();
        }
    }

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Money in BDT: up to 16 digits before the point and 2 after (e.g. 12345.67).
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

        // PostgreSQL's "timestamp with time zone" accepts only UTC values.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    /// <summary>
    /// Fills in CreatedAtUtc for new rows and UpdatedAtUtc for changed rows,
    /// so no business code has to remember to do it.
    /// </summary>
    private void ApplyAuditTimestamps()
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(e => e.CreatedAtUtc).CurrentValue = nowUtc;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(e => e.UpdatedAtUtc).CurrentValue = nowUtc;
            }
        }
    }
}
