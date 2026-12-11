using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="Mess"/> to the <c>Messes</c> table.</summary>
internal sealed class MessConfiguration : IEntityTypeConfiguration<Mess>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Mess> builder)
    {
        builder.ToTable("Messes");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Name)
            .HasMaxLength(Mess.NameMaxLength)
            .IsRequired();

        builder.Property(m => m.JoinCode)
            .HasMaxLength(Mess.JoinCodeLength)
            .IsFixedLength()
            .IsRequired();

        // A join code must point to exactly one mess.
        builder.HasIndex(m => m.JoinCode).IsUnique();

        // Memberships and rules belong to the mess and are removed with it.
        builder.HasMany(m => m.Members)
            .WithOne()
            .HasForeignKey(member => member.MessId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(m => m.Rules)
            .WithOne()
            .HasForeignKey(rules => rules.MessId)
            .OnDelete(DeleteBehavior.Cascade);

        // EF writes to the private lists (_members, _rules), so outside code
        // can only change them through the entity's own methods.
        builder.Navigation(m => m.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(m => m.Rules).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Calculated in code, not stored.
        builder.Ignore(m => m.CurrentRules);
        builder.Ignore(m => m.Manager);
    }
}
