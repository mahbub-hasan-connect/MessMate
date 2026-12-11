using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="MessRules"/> to the <c>MessRules</c> table.</summary>
internal sealed class MessRulesConfiguration : IEntityTypeConfiguration<MessRules>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MessRules> builder)
    {
        builder.ToTable("MessRules");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Content)
            .HasMaxLength(MessRules.ContentMaxLength)
            .IsRequired();

        // Each version number appears once per mess (v1, v2, v3, ...).
        builder.HasIndex(r => new { r.MessId, r.Version }).IsUnique();
    }
}
