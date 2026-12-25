using MessMate.Domain.Common;
using MessMate.Domain.Entities;

namespace MessMate.Tests.Domain;

public class PhoneTests
{
    /// <summary>Creates a profile with this phone number and returns the stored phone.</summary>
    private static string Check(string phone) =>
        MemberProfile.Create(Guid.NewGuid(), new MemberProfileDetails(
            "Alice", phone, "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University")).Phone;

    [Theory]
    [InlineData("01312345678")]
    [InlineData("01412345678")]
    [InlineData("01512345678")]
    [InlineData("01612345678")]
    [InlineData("01712345678")]
    [InlineData("01812345678")]
    [InlineData("01912345678")]
    public void Phone_ElevenDigitsWithOperatorCode_IsAccepted(string phone)
    {
        Assert.Equal(phone, Check(phone));
    }

    [Fact]
    public void Phone_SpacesAndDashes_AreRemoved()
    {
        Assert.Equal("01712345678", Check(" 017-1234 5678 "));
    }

    [Theory]
    [InlineData("017123456789")] // 12 digits
    [InlineData("0171234567")] // 10 digits
    [InlineData("+8801712345678")] // country code makes it longer than 11 digits
    public void Phone_NotElevenDigits_IsRejected(string phone)
    {
        var error = Assert.Throws<DomainException>(() => Check(phone));
        Assert.Contains("11 digits", error.Message);
    }

    [Theory]
    [InlineData("01212345678")]
    [InlineData("01112345678")]
    [InlineData("01012345678")]
    [InlineData("02012345678")]
    public void Phone_UnknownOperatorCode_IsRejected(string phone)
    {
        var error = Assert.Throws<DomainException>(() => Check(phone));
        Assert.Contains("must start with 013", error.Message);
    }

    private static MemberProfile Create(string own, string guardian, string emergency) =>
        MemberProfile.Create(Guid.NewGuid(), new MemberProfileDetails(
            "Alice", own, "Dhaka", "Guardian", guardian, "Emergency", emergency, "Dhaka University"));

    [Theory]
    [InlineData("01711111111", "01733333333", "Guardian phone")]
    [InlineData("017-1111 1111", "01733333333", "Guardian phone")] // the same number typed differently
    [InlineData("01722222222", "01711111111", "Emergency contact phone")]
    public void ContactPhone_SameAsOwnPhone_IsRejected(string guardian, string emergency, string field)
    {
        var error = Assert.Throws<DomainException>(() => Create("01711111111", guardian, emergency));
        Assert.Contains($"{field} cannot be the member's own", error.Message);
    }

    [Fact]
    public void GuardianAndEmergencyPhone_MayBeTheSame()
    {
        var profile = Create("01711111111", "01722222222", "01722222222");
        Assert.Equal(profile.GuardianPhone, profile.EmergencyContactPhone);
    }

    [Fact]
    public void Update_WithOwnPhoneAsGuardian_LeavesTheProfileUnchanged()
    {
        var profile = Create("01711111111", "01722222222", "01733333333");
        Assert.Throws<DomainException>(() => profile.Update(new MemberProfileDetails(
            "New name", "01722222222", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University")));
        Assert.Equal("Alice", profile.FullName);
        Assert.Equal("01711111111", profile.Phone);
    }
}
