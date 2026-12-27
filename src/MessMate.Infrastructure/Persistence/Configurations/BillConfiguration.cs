using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Table setup for <see cref="Bill"/>.</summary>
internal sealed class BillConfiguration : IEntityTypeConfiguration<Bill>
{
    public void Configure(EntityTypeBuilder<Bill> builder)
    {
        builder.ToTable("Bills");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.Note).HasMaxLength(Bill.NoteMaxLength);
        builder.Property(b => b.CustomName).HasMaxLength(Bill.CustomNameMaxLength);

        // Custom shares live in their own table and are deleted with their bill.
        builder.HasMany(b => b.FixedShares)
            .WithOne()
            .HasForeignKey(s => s.BillId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(b => b.FixedShares).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(b => b.IsCustomSplit);
        builder.Ignore(b => b.FixedShareAmounts);

        // "My bills" and the bill list read all bills of one month at once.
        builder.HasIndex(b => b.MonthPeriodId);

        builder.HasOne<Mess>()
            .WithMany()
            .HasForeignKey(b => b.MessId)
            .OnDelete(DeleteBehavior.Cascade);

        // Why NoAction: these rows already go with the mess. PostgreSQL checks NoAction only when
        // the whole delete is done, so removing a mess works whichever table it empties first.
        builder.HasOne<MonthPeriod>()
            .WithMany()
            .HasForeignKey(b => b.MonthPeriodId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
