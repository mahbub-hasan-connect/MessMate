using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="MemberDocument"/> to the <c>MemberDocuments</c> table.</summary>
internal sealed class MemberDocumentConfiguration : IEntityTypeConfiguration<MemberDocument>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MemberDocument> builder)
    {
        builder.ToTable("MemberDocuments");
        builder.HasKey(d => d.Id);

        // One file per kind per user; a new upload replaces it.
        builder.HasIndex(d => new { d.UserId, d.Kind }).IsUnique();

        builder.Property(d => d.FileName).HasMaxLength(MemberDocument.FileNameMaxLength).IsRequired();
        builder.Property(d => d.ContentType).HasMaxLength(MemberDocument.ContentTypeMaxLength).IsRequired();
        builder.Property(d => d.StorageKey).HasMaxLength(MemberDocument.StorageKeyMaxLength).IsRequired();
    }
}
