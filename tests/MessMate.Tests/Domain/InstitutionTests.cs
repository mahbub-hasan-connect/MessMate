using MessMate.Domain.Common;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Domain;

/// <summary>Institution / office is a required part of the personal details.</summary>
public class InstitutionTests
{
    private static MemberProfile Create(string? institution) =>
        MemberProfile.Create(Guid.NewGuid(), new MemberProfileDetails(
            "Alice", "01712345678", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", institution));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Institution_Missing_IsRejected(string? institution)
    {
        var error = Assert.Throws<DomainException>(() => Create(institution));
        Assert.Contains("Institution / office is required", error.Message);
    }

    [Fact]
    public void Institution_IsTrimmedAndStored()
    {
        Assert.Equal("BUET", Create("  BUET ").Institution);
    }
}
