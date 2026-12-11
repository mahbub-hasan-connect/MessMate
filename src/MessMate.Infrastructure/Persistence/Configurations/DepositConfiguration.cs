using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Table setup for <see cref="Deposit"/>.</summary>
internal sealed class DepositConfiguration : IEntityTypeConfiguration<Deposit>
{
    public void Configure(EntityTypeBuilder<Deposit> builder)
    {
        builder.ToTable("Deposits");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Note).HasMaxLength(Deposit.NoteMaxLength);

        // Settlement reads all deposits of one month at once.
        builder.HasIndex(d => d.MonthPeriodId);

        builder.HasOne<MessMember>()
            .WithMany()
            .HasForeignKey(d => d.MessMemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Why Restrict: SQL Server refuses two cascade paths into one table
        // (Mess → Members → Deposits and Mess → MonthPeriods → Deposits).
        builder.HasOne<MonthPeriod>()
            .WithMany()
            .HasForeignKey(d => d.MonthPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
