using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Deposits;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// Meal-fund deposits. The clock is 23 Nov 2026, 15:00 Bangladesh time;
/// the Manager and Alice moved in that day.
/// </summary>
public sealed class DepositServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 23);

    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 23, 15, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeMonthRepository _months = new();
    private readonly FakeDepositRepository _deposits = new();
    private readonly FakeAuditLogRepository _audit = new();

    private readonly MessService _messService;
    private readonly DepositService _depositService;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private Guid _messId;
    private Guid _aliceMemberId;

    public DepositServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        _depositService = new DepositService(_messes, _months, _deposits, _audit, _profiles, _clock);
    }

    private async Task SetUpAsync()
    {
        foreach (var (id, name) in new[] { (_managerId, "Manager"), (_aliceId, "Alice") })
        {
            await new ProfileService(_profiles).SubmitAsync(id, new SubmitProfileRequest(
                name, "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University"));
        }

        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;

        var application = await _messService.JoinAsync(_aliceId, new JoinMessRequest(mess.JoinCode!, 1));
        _aliceMemberId = application.MemberId;
    }

    [Fact]
    public async Task Manager_RecordsDeposit_AndItAppearsInTheMonthWithTotal()
    {
        await SetUpAsync();

        await _depositService.RecordAsync(_managerId, _messId, new RecordDepositRequest(_aliceMemberId, 2000, Today, "bKash"));
        await _depositService.RecordAsync(_managerId, _messId, new RecordDepositRequest(_aliceMemberId, 500.555m, Today, null));

        var month = await _depositService.ListMonthAsync(_aliceId, _messId, 2026, 11);

        Assert.Equal(2, month.Deposits.Count);
        Assert.Equal(2500.56m, month.Total); // 500.555 is rounded to 500.56
        Assert.All(month.Deposits, d => Assert.Equal("Alice", d.MemberName));
        Assert.Equal(2, _audit.Entries.Count(e => e.Action == "DepositRecorded"));
    }

    [Fact]
    public async Task Month_ShowsEachMembersTotal_IncludingThoseWhoGaveNothing()
    {
        await SetUpAsync();

        await _depositService.RecordAsync(_managerId, _messId, new RecordDepositRequest(_aliceMemberId, 2000, Today, null));
        await _depositService.RecordAsync(_managerId, _messId, new RecordDepositRequest(_aliceMemberId, 1000, Today.AddDays(-1), null));

        var byMember = (await _depositService.ListMonthAsync(_managerId, _messId, 2026, 11)).ByMember;

        Assert.Equal(
            [("Alice", 3000m, 2, (DateOnly?)Today), ("Manager", 0m, 0, null)],
            byMember.Select(t => (t.MemberName, t.Total, t.Count, t.LastDate)).ToList());
    }

    [Fact]
    public async Task Member_CannotRecordDeposit()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _depositService.RecordAsync(
            _aliceId, _messId, new RecordDepositRequest(_aliceMemberId, 1000, Today, null)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    [InlineData(100_001)]
    public async Task InvalidAmount_IsRejected(decimal amount)
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _depositService.RecordAsync(
            _managerId, _messId, new RecordDepositRequest(_aliceMemberId, amount, Today, null)));
    }

    [Fact]
    public async Task FutureDate_IsRejected()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _depositService.RecordAsync(
            _managerId, _messId, new RecordDepositRequest(_aliceMemberId, 1000, Today.AddDays(1), null)));
    }

    [Fact]
    public async Task Manager_CanDeleteDeposit_WhileMonthIsOpen()
    {
        await SetUpAsync();
        var deposit = await _depositService.RecordAsync(
            _managerId, _messId, new RecordDepositRequest(_aliceMemberId, 1000, Today, null));

        await _depositService.DeleteAsync(_managerId, _messId, deposit.DepositId);

        Assert.Equal(0, _deposits.Count);
        Assert.Contains(_audit.Entries, e => e.Action == "DepositDeleted");
    }
}
