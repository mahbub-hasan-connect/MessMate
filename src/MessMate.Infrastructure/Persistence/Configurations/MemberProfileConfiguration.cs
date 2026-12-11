using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="MemberProfile"/> to the <c>MemberProfiles</c> table.</summary>
internal sealed class MemberProfileConfiguration : IEntityTypeConfiguration<MemberProfile>
{
    private const int PhoneMaxLength = 20;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MemberProfile> builder)
    {
        builder.ToTable("MemberProfiles");
        builder.HasKey(p => p.Id);

        // One profile per user account.
        builder.HasIndex(p => p.UserId).IsUnique();

        builder.Property(p => p.FullName).HasMaxLength(MemberProfile.NameMaxLength).IsRequired();
        builder.Property(p => p.Phone).HasMaxLength(PhoneMaxLength).IsRequired();
        builder.Property(p => p.HomeAddress).HasMaxLength(MemberProfile.AddressMaxLength).IsRequired();
        builder.Property(p => p.GuardianName).HasMaxLength(MemberProfile.NameMaxLength).IsRequired();
        builder.Property(p => p.GuardianPhone).HasMaxLength(PhoneMaxLength).IsRequired();
        builder.Property(p => p.EmergencyContactName).HasMaxLength(MemberProfile.NameMaxLength).IsRequired();
        builder.Property(p => p.EmergencyContactPhone).HasMaxLength(PhoneMaxLength).IsRequired();
        builder.Property(p => p.Institution).HasMaxLength(MemberProfile.InstitutionMaxLength);
        builder.Property(p => p.PhotoPath).HasMaxLength(MemberProfile.FilePathMaxLength);
        builder.Property(p => p.IdDocumentPath).HasMaxLength(MemberProfile.FilePathMaxLength);
    }
}
