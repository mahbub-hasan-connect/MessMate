using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// Tests <see cref="ProfileService"/> against a hand-written in-memory fake of
/// <see cref="IMemberProfileRepository"/> — no database, no mocking library.
/// This is the payoff of keeping Application dependent only on that interface:
/// its use cases are testable in isolation from EF Core and SQL Server.
/// </summary>
public sealed class ProfileServiceTests
{
    private static SubmitProfileRequest ValidRequest() => new(
        FullName: "Mohammad Adnan Samee",
        Phone: "+8801712345678",
        HomeAddress: "123 Mirpur Road, Dhaka",
        GuardianName: "Abdul Samee",
        GuardianPhone: "+8801812345678",
        EmergencyContactName: "Jamal Uddin",
        EmergencyContactPhone: "+8801912345678",
        Institution: "BUET");

    [Fact]
    public async Task SubmitAsync_FirstTime_CreatesProfile()
    {
        var repository = new FakeMemberProfileRepository();
        var service = new ProfileService(repository);
        var userId = Guid.NewGuid();

        var result = await service.SubmitAsync(userId, ValidRequest());

        Assert.Equal(userId, result.UserId);
        Assert.Equal("Mohammad Adnan Samee", result.FullName);
        Assert.Equal(1, repository.Count);
    }

    [Fact]
    public async Task SubmitAsync_SecondTime_UpdatesInPlace_DoesNotDuplicate()
    {
        var repository = new FakeMemberProfileRepository();
        var service = new ProfileService(repository);
        var userId = Guid.NewGuid();

        await service.SubmitAsync(userId, ValidRequest());
        var updated = await service.SubmitAsync(
            userId,
            ValidRequest() with { FullName = "M. A. Samee", Institution = "BUET EEE" });

        Assert.Equal("M. A. Samee", updated.FullName);
        Assert.Equal("BUET EEE", updated.Institution);
        Assert.Equal(1, repository.Count);
    }

    [Fact]
    public async Task GetByUserIdAsync_UnknownUser_ReturnsNull()
    {
        var service = new ProfileService(new FakeMemberProfileRepository());

        var result = await service.GetByUserIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("12")]
    public async Task SubmitAsync_InvalidPhone_ThrowsAndPersistsNothing(string invalidPhone)
    {
        var repository = new FakeMemberProfileRepository();
        var service = new ProfileService(repository);

        await Assert.ThrowsAsync<DomainException>(
            () => service.SubmitAsync(Guid.NewGuid(), ValidRequest() with { Phone = invalidPhone }));

        Assert.Equal(0, repository.Count);
    }

    [Fact]
    public async Task SubmitAsync_MissingFullName_ThrowsAndPersistsNothing()
    {
        var repository = new FakeMemberProfileRepository();
        var service = new ProfileService(repository);

        await Assert.ThrowsAsync<DomainException>(
            () => service.SubmitAsync(Guid.NewGuid(), ValidRequest() with { FullName = "" }));

        Assert.Equal(0, repository.Count);
    }
}
