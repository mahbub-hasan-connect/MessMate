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

        // Why Restrict: SQL Server refuses two cascade paths into one table
        // (Mess → Members → Acceptances and Mess → Rules → Acceptances).
        // Acceptances are already removed through the member cascade.
        builder.HasOne<MessRules>()
            .WithMany()
            .HasForeignKey(a => a.MessRulesId)
            .OnDelete(DeleteBehavior.Restrict);

        // A member accepts each rules version at most once.
        builder.HasIndex(a => new { a.MessMemberId, a.MessRulesId }).IsUnique();
    }
}
