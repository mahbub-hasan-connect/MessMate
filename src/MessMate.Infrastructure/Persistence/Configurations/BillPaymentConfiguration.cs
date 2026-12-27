using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Table setup for <see cref="BillPayment"/>.</summary>
internal sealed class BillPaymentConfiguration : IEntityTypeConfiguration<BillPayment>
{
    public void Configure(EntityTypeBuilder<BillPayment> builder)
    {
        builder.ToTable("BillPayments");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Note).HasMaxLength(BillPayment.NoteMaxLength);

        // Bills pages read all payments of one month at once.
        builder.HasIndex(p => p.MonthPeriodId);

        builder.HasOne<MessMember>()
            .WithMany()
            .HasForeignKey(p => p.MessMemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Why NoAction: these rows already go with the member. PostgreSQL checks NoAction only when
        // the whole delete is done, so removing a mess works whichever table it empties first.
        builder.HasOne<MonthPeriod>()
            .WithMany()
            .HasForeignKey(p => p.MonthPeriodId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
