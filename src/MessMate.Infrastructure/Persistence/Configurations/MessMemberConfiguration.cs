using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="MessMember"/> to the <c>MessMembers</c> table.</summary>
internal sealed class MessMemberConfiguration : IEntityTypeConfiguration<MessMember>
{
    private const int EnumMaxLength = 20;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MessMember> builder)
    {
        builder.ToTable("MessMembers");
        builder.HasKey(m => m.Id);

        // Enums are stored as text ("Manager", "Active") so the database stays readable.
        builder.Property(m => m.Role)
            .HasConversion<string>()
            .HasMaxLength(EnumMaxLength);

        builder.Property(m => m.Status)
            .HasConversion<string>()
            .HasMaxLength(EnumMaxLength);

        builder.Property(m => m.RoomNumber).HasMaxLength(MessMember.RoomMaxLength);
        builder.Property(m => m.DecisionNote).HasMaxLength(MessMember.DecisionNoteMaxLength);

        // One membership row per person per mess (re-joining reuses the same row).
        builder.HasIndex(m => new { m.MessId, m.UserId }).IsUnique();

        // Fast lookup of "which messes does this user belong to?".
        builder.HasIndex(m => m.UserId);

        // Database safety net for FR-PERM-01: at most one active Manager per mess,
        // even if two requests try to promote someone at the same moment.
        builder.HasIndex(m => m.MessId, "UX_MessMembers_OneActiveManager")
            .IsUnique()
            .HasFilter($"\"Role\" = '{MemberRole.Manager}' AND \"Status\" = '{MembershipStatus.Active}'");

        builder.HasMany(m => m.RuleAcceptances)
            .WithOne()
            .HasForeignKey(a => a.MessMemberId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(m => m.RuleAcceptances).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(m => m.IsActive);
    }
}
