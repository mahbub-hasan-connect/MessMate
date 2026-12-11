using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="MonthPeriod"/> to the <c>MonthPeriods</c> table.</summary>
internal sealed class MonthPeriodConfiguration : IEntityTypeConfiguration<MonthPeriod>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MonthPeriod> builder)
    {
        builder.ToTable("MonthPeriods");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);

        // A mess has each calendar month at most once.
        builder.HasIndex(m => new { m.MessId, m.Year, m.Month }).IsUnique();

        builder.HasOne<Mess>()
            .WithMany()
            .HasForeignKey(m => m.MessId)
            .OnDelete(DeleteBehavior.Cascade);

        // Computed from Year and Month, not stored.
        builder.Ignore(m => m.FirstDay);
        builder.Ignore(m => m.LastDay);
    }
}
