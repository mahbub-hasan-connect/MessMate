using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="BazarLine"/> to the <c>BazarLines</c> table.</summary>
internal sealed class BazarLineConfiguration : IEntityTypeConfiguration<BazarLine>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<BazarLine> builder)
    {
        builder.ToTable("BazarLines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.ItemName).HasMaxLength(CatalogItem.NameMaxLength);
        builder.Property(l => l.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Unit).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.BaseUnit).HasConversion<string>().HasMaxLength(20);

        // More decimal places than money: 1 piece = 0.0833 dozen, 125 g = 0.125 kg.
        builder.Property(l => l.Quantity).HasPrecision(18, 3);
        builder.Property(l => l.BaseQuantity).HasPrecision(18, 4);

        // Consumption reports group by item.
        builder.HasIndex(l => l.ItemId);

        // NoAction: an item with purchase history is archived, never deleted on its own.
        builder.HasOne<CatalogItem>()
            .WithMany()
            .HasForeignKey(l => l.ItemId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
