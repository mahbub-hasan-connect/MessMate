using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Table setup for <see cref="BillShare"/>.</summary>
internal sealed class BillShareConfiguration : IEntityTypeConfiguration<BillShare>
{
    public void Configure(EntityTypeBuilder<BillShare> builder)
    {
        builder.ToTable("BillShares");
        builder.HasKey(s => s.Id);

        // One custom share per member per bill.
        builder.HasIndex(s => new { s.BillId, s.MessMemberId }).IsUnique();

        // Why NoAction: these rows already go with the bill. PostgreSQL checks NoAction only when
        // the whole delete is done, so removing a mess works whichever table it empties first.
        builder.HasOne<MessMember>()
            .WithMany()
            .HasForeignKey(s => s.MessMemberId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
