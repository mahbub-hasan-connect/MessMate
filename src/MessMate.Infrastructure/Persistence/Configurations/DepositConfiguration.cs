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

        // Why NoAction: these rows already go with the member. PostgreSQL checks NoAction only when
        // the whole delete is done, so removing a mess works whichever table it empties first.
        builder.HasOne<MonthPeriod>()
            .WithMany()
            .HasForeignKey(d => d.MonthPeriodId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
