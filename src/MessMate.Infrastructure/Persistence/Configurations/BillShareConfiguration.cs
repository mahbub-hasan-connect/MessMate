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

        // Why NoAction: the bill already cascades; a second cascade path from members is refused by SQL Server.
        builder.HasOne<MessMember>()
            .WithMany()
            .HasForeignKey(s => s.MessMemberId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
