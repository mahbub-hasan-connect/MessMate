using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="MealEntry"/> to the <c>MealEntries</c> table.</summary>
internal sealed class MealEntryConfiguration : IEntityTypeConfiguration<MealEntry>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MealEntry> builder)
    {
        builder.ToTable("MealEntries");
        builder.HasKey(e => e.Id);

        // Whole or half meals (e.g. 1.5), at most 10 a day.
        builder.Property(e => e.Count).HasPrecision(4, 1);

        // One row per member per day.
        builder.HasIndex(e => new { e.MessMemberId, e.Date }).IsUnique();

        // The meal board reads a whole mess's month at once.
        builder.HasIndex(e => new { e.MessId, e.Date });

        builder.HasOne<MessMember>()
            .WithMany()
            .HasForeignKey(e => e.MessMemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Why Restrict: SQL Server refuses two cascade paths into one table
        // (Mess → Members → MealEntries and Mess → MonthPeriods → MealEntries).
        builder.HasOne<MonthPeriod>()
            .WithMany()
            .HasForeignKey(e => e.MonthPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        // MessId is a plain indexed copy (no foreign key) for the same multiple-cascade reason.
    }
}
