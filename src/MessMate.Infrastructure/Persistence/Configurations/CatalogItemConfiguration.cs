using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CatalogItem"/> to the <c>CatalogItems</c> table.</summary>
internal sealed class CatalogItemConfiguration : IEntityTypeConfiguration<CatalogItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CatalogItem> builder)
    {
        builder.ToTable("CatalogItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Name).HasMaxLength(CatalogItem.NameMaxLength);
        builder.Property(i => i.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.BaseUnit).HasConversion<string>().HasMaxLength(20);

        // Item names are unique per mess, ignoring case like the check in CatalogService.
        // PostgreSQL compares text case-sensitively unless the column says otherwise.
        builder.Property(i => i.Name).UseCollation(AppDbContext.CaseInsensitive);
        builder.HasIndex(i => new { i.MessId, i.Name }).IsUnique();

        builder.HasOne<Mess>()
            .WithMany()
            .HasForeignKey(i => i.MessId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
