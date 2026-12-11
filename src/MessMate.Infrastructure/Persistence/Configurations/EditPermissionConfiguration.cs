using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="EditPermission"/> to the <c>EditPermissions</c> table.</summary>
internal sealed class EditPermissionConfiguration : IEntityTypeConfiguration<EditPermission>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EditPermission> builder)
    {
        builder.ToTable("EditPermissions");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Area).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.Reason).HasMaxLength(EditPermission.TextMaxLength);
        builder.Property(p => p.DecisionNote).HasMaxLength(EditPermission.TextMaxLength);

        builder.HasIndex(p => p.MessId);

        builder.HasOne<MessMember>()
            .WithMany()
            .HasForeignKey(p => p.MessMemberId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
