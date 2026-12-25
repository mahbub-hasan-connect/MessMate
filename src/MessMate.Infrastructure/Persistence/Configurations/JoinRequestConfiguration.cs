using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="JoinRequest"/> to the <c>JoinRequests</c> table.</summary>
internal sealed class JoinRequestConfiguration : IEntityTypeConfiguration<JoinRequest>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<JoinRequest> builder)
    {
        builder.ToTable("JoinRequests");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Note).HasMaxLength(JoinRequest.NoteMaxLength);
        builder.HasIndex(r => new { r.MessId, r.Status });

        // Database safety net: a person has at most one open request, even if they press the button twice.
        builder.HasIndex(r => r.UserId, "UX_JoinRequests_OnePendingPerUser")
            .IsUnique()
            .HasFilter($"\"Status\" = {(int)JoinRequestStatus.Pending}");

        builder.HasOne<Mess>().WithMany().HasForeignKey(r => r.MessId).OnDelete(DeleteBehavior.Cascade);
    }
}
