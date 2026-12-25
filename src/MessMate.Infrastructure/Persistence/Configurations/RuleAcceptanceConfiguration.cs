using MessMate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MessMate.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="RuleAcceptance"/> to the <c>RuleAcceptances</c> table.</summary>
internal sealed class RuleAcceptanceConfiguration : IEntityTypeConfiguration<RuleAcceptance>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RuleAcceptance> builder)
    {
        builder.ToTable("RuleAcceptances");
        builder.HasKey(a => a.Id);

        // Why NoAction: these rows already go with the member. PostgreSQL checks NoAction only when
        // the whole delete is done, so removing a mess works whichever table it empties first.
        builder.HasOne<MessRules>()
            .WithMany()
            .HasForeignKey(a => a.MessRulesId)
            .OnDelete(DeleteBehavior.NoAction);

        // A member accepts each rules version at most once.
        builder.HasIndex(a => new { a.MessMemberId, a.MessRulesId }).IsUnique();
    }
}
