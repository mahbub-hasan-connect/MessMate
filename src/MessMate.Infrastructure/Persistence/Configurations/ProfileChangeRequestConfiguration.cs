using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="ProfileChangeRequest"/> to the <c>ProfileChangeRequests</c> table.</summary>
internal sealed class ProfileChangeRequestConfiguration : IEntityTypeConfiguration<ProfileChangeRequest>
{
    private const int PhoneMaxLength = 20;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProfileChangeRequest> builder)
    {
        builder.ToTable("ProfileChangeRequests");
        builder.HasKey(r => r.Id);
        builder.HasIndex(r => new { r.MessId, r.Status });
        builder.HasIndex(r => new { r.MessMemberId, r.Status });

        builder.HasOne<Mess>().WithMany().HasForeignKey(r => r.MessId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MessMember>().WithMany().HasForeignKey(r => r.MessMemberId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(r => r.FullName).HasMaxLength(MemberProfile.NameMaxLength).IsRequired();
        builder.Property(r => r.Phone).HasMaxLength(PhoneMaxLength).IsRequired();
        builder.Property(r => r.HomeAddress).HasMaxLength(MemberProfile.AddressMaxLength).IsRequired();
        builder.Property(r => r.GuardianName).HasMaxLength(MemberProfile.NameMaxLength).IsRequired();
        builder.Property(r => r.GuardianPhone).HasMaxLength(PhoneMaxLength).IsRequired();
        builder.Property(r => r.EmergencyContactName).HasMaxLength(MemberProfile.NameMaxLength).IsRequired();
        builder.Property(r => r.EmergencyContactPhone).HasMaxLength(PhoneMaxLength).IsRequired();
        builder.Property(r => r.Institution).HasMaxLength(MemberProfile.InstitutionMaxLength);
        builder.Ignore(r => r.Details);
    }
}
