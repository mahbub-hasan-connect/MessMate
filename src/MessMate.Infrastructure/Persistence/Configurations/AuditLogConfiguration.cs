using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="AuditLog"/> to the append-only <c>AuditLogs</c> table.</summary>
internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.EntityName).HasMaxLength(100);
        builder.Property(a => a.Action).HasMaxLength(100);
        builder.Property(a => a.OldValue).HasMaxLength(AuditLog.ValueMaxLength);
        builder.Property(a => a.NewValue).HasMaxLength(AuditLog.ValueMaxLength);

        // "Latest changes in this mess" is the main query.
        builder.HasIndex(a => new { a.MessId, a.AtUtc });

        // Deliberately no foreign keys: history must survive even if the record it
        // describes is deleted later.
    }
}
