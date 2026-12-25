using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="BazarEntry"/> to the <c>BazarEntries</c> table.</summary>
internal sealed class BazarEntryConfiguration : IEntityTypeConfiguration<BazarEntry>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<BazarEntry> builder)
    {
        builder.ToTable("BazarEntries");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Note).HasMaxLength(BazarEntry.NoteMaxLength);
        builder.Property(e => e.DecisionNote).HasMaxLength(BazarEntry.NoteMaxLength);

        builder.HasIndex(e => new { e.MessId, e.Date });
        builder.HasIndex(e => e.MonthPeriodId);

        builder.HasOne<MessMember>()
            .WithMany()
            .HasForeignKey(e => e.BuyerMemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Why NoAction: these rows already go with the member. PostgreSQL checks NoAction only when
        // the whole delete is done, so removing a mess works whichever table it empties first.
        builder.HasOne<MonthPeriod>()
            .WithMany()
            .HasForeignKey(e => e.MonthPeriodId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(e => e.Lines)
            .WithOne()
            .HasForeignKey(l => l.BazarEntryId)
            .OnDelete(DeleteBehavior.Cascade);

        // EF writes to the private _lines list, so lines change only through BazarEntry's methods.
        builder.Navigation(e => e.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
