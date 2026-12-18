using MessMate.Application.Common.Exceptions;
using MessMate.Application.Features.Bazar;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Permissions;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using MessMate.Tests.Application.Fakes;

namespace MessMate.Tests.Application;

/// <summary>
/// Catalog, bazar entries, Manager-only approval and edit rights (FR-BAZ-01 to 10, FR-PERM-02).
/// The clock is 23 Nov 2026, 15:00 Bangladesh time; both members moved in that day.
/// </summary>
public sealed class BazarServiceTests
{
    private static readonly DateOnly Today = new(2026, 11, 23);

    private readonly FixedTimeProvider _clock = new(new DateTime(2026, 11, 23, 15, 0, 0));
    private readonly FakeMessRepository _messes = new();
    private readonly FakeMemberProfileRepository _profiles = new();
    private readonly FakeMonthRepository _months = new();
    private readonly FakeCatalogRepository _catalog = new();
    private readonly FakeBazarRepository _bazar = new();
    private readonly FakeEditPermissionRepository _permissions = new();
    private readonly FakeAuditLogRepository _audit = new();

    private readonly MessService _messService;
    private readonly CatalogService _catalogService;
    private readonly BazarService _bazarService;
    private readonly PermissionService _permissionService;

    private readonly Guid _managerId = Guid.NewGuid();
    private readonly Guid _aliceId = Guid.NewGuid();
    private readonly Guid _bobId = Guid.NewGuid();
    private Guid _messId;
    private Guid _aliceMemberId;
    private Guid _potatoId;
    private Guid _garlicId;

    public BazarServiceTests()
    {
        _messService = new MessService(_messes, _profiles, _clock);
        _catalogService = new CatalogService(_messes, _catalog, _bazar, _audit, _clock);
        _bazarService = new BazarService(_messes, _months, _bazar, _catalog, _permissions, _audit, _profiles, _clock);
        _permissionService = new PermissionService(_messes, _permissions, _audit, _profiles, _clock);
    }

    /// <summary>A mess with the default catalog, its Manager, and active members Alice and Bob.</summary>
    private async Task SetUpAsync()
    {
        foreach (var (id, name) in new[] { (_managerId, "Manager"), (_aliceId, "Alice"), (_bobId, "Bob") })
        {
            await new ProfileService(_profiles).SubmitAsync(id, new SubmitProfileRequest(
                name, "01711111111", "Dhaka", "Guardian", "01722222222", "Emergency", "01733333333", "Dhaka University"));
        }

        var mess = await _messService.CreateAsync(_managerId, new CreateMessRequest("Green View Mess"));
        _messId = mess.MessId;

        foreach (var userId in new[] { _aliceId, _bobId })
        {
            var application = await _messService.JoinAsync(userId, new JoinMessRequest(mess.JoinCode!, 1));
            if (userId == _aliceId)
            {
                _aliceMemberId = application.MemberId;
            }
        }

        var items = await _catalogService.AddDefaultsAsync(_managerId, _messId);
        _potatoId = items.Single(i => i.Name == "Potato").ItemId;
        _garlicId = items.Single(i => i.Name == "Garlic").ItemId;
    }

    /// <summary>Alice's purchase: 2 kg potato at ৳40/kg (= ৳80) and 500 g garlic for ৳100 total.</summary>
    private Task<BazarEntryResponse> AliceBuysAsync() =>
        _bazarService.CreateAsync(_aliceId, _messId, new CreateBazarRequest(null, Today, "Weekly bazar",
        [
            new BazarLineRequest(_potatoId, null, null, 2, MeasureUnit.Kg, 40, null),
            new BazarLineRequest(_garlicId, null, null, 500, MeasureUnit.Gram, null, 100),
        ]));

    private UpdateBazarRequest PotatoUpdate(decimal kg) =>
        new(Today, null, [new BazarLineRequest(_potatoId, null, null, kg, MeasureUnit.Kg, 40, null)]);

    // ------------------------------------------------------------------ Catalog

    [Fact]
    public async Task AddDefaults_IsSafeToRunTwice()
    {
        await SetUpAsync();

        var secondRun = await _catalogService.AddDefaultsAsync(_managerId, _messId);

        Assert.Empty(secondRun);
    }

    [Fact]
    public async Task AddItem_ByMember_IsForbidden_AndDuplicateNameIsRejected()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _catalogService.AddAsync(
            _aliceId, _messId, new CatalogItemRequest("Mango", ItemCategory.Snacks, MeasureUnit.Kg)));
        await Assert.ThrowsAsync<DomainException>(() => _catalogService.AddAsync(
            _managerId, _messId, new CatalogItemRequest("potato", ItemCategory.Vegetables, MeasureUnit.Kg)));
    }

    [Fact]
    public async Task ArchivedItems_AreHiddenUnlessAsked()
    {
        await SetUpAsync();
        await _catalogService.ArchiveAsync(_managerId, _messId, _potatoId);

        var visible = await _catalogService.ListAsync(_aliceId, _messId, includeArchived: false);
        var all = await _catalogService.ListAsync(_aliceId, _messId, includeArchived: true);

        Assert.DoesNotContain(visible, i => i.ItemId == _potatoId);
        Assert.Contains(all, i => i.ItemId == _potatoId);
    }

    // ------------------------------------------------------------------ Calculation (US-04)

    [Fact]
    public async Task CreateBazar_CalculatesLinesAndTotal_AndStartsPending()
    {
        await SetUpAsync();

        var entry = await AliceBuysAsync();

        var potato = entry.Lines.Single(l => l.ItemId == _potatoId);
        var garlic = entry.Lines.Single(l => l.ItemId == _garlicId);
        Assert.Equal(80m, potato.LineTotal);              // 2 kg × ৳40
        Assert.Equal(0.5m, garlic.BaseQuantity);          // 500 g → 0.5 kg
        Assert.Equal(200m, garlic.UnitPrice);             // ৳100 ÷ 0.5 kg
        Assert.Equal(180m, entry.Total);
        Assert.Equal(BazarStatus.Pending, entry.Status);
    }

    [Fact]
    public async Task CustomItem_UsesTheBaseOfTheTypedUnit()
    {
        await SetUpAsync();

        var entry = await _bazarService.CreateAsync(_aliceId, _messId, new CreateBazarRequest(null, Today, null,
            [new BazarLineRequest(null, "Fuchka", ItemCategory.Snacks, 10, MeasureUnit.Piece, null, 100)]));

        var line = Assert.Single(entry.Lines);
        Assert.Equal(MeasureUnit.Piece, line.BaseUnit);
        Assert.Equal(10m, line.UnitPrice);
    }

    [Fact]
    public async Task ItemNames_SuggestCatalogAndPreviouslyUsedNames_ExistingSpellingWins()
    {
        await SetUpAsync();
        foreach (var (name, category, unit) in new[]
        {
            ("Fuchka", ItemCategory.Snacks, MeasureUnit.Piece),
            ("rice", ItemCategory.Grocery, MeasureUnit.Kg), // the catalog already has "Rice"
        })
        {
            var entry = await _bazarService.CreateAsync(_aliceId, _messId, new CreateBazarRequest(null, Today, null,
                [new BazarLineRequest(null, name, category, 1, unit, null, 100)]));
            await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);
        }

        await _bazarService.CreateAsync(_aliceId, _messId, new CreateBazarRequest(null, Today, null,
            [new BazarLineRequest(null, "Jhalmuri", ItemCategory.Snacks, 1, MeasureUnit.Piece, null, 50)])); // still pending

        var names = await _catalogService.ListItemNamesAsync(_aliceId, _messId);

        var rice = Assert.Single(names, n => n.Name.Equals("rice", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Rice", rice.Name);
        Assert.NotNull(rice.ItemId);
        Assert.Equal(new ItemNameSuggestion("Fuchka", ItemCategory.Snacks, MeasureUnit.Piece, null), Assert.Single(names, n => n.Name == "Fuchka"));
        Assert.DoesNotContain(names, n => n.Name == "Jhalmuri");
        Assert.Equal(names.OrderBy(n => n.Name, StringComparer.OrdinalIgnoreCase).Select(n => n.Name), names.Select(n => n.Name));
    }

    [Fact]
    public async Task ItemNames_NotForOutsiders()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _catalogService.ListItemNamesAsync(Guid.NewGuid(), _messId));
    }

    [Theory]
    [InlineData(2, MeasureUnit.Kg, 40, 80)]          // both unit price and total
    [InlineData(0, MeasureUnit.Kg, 40, null)]        // zero quantity (FR-BAZ-10)
    [InlineData(1, MeasureUnit.Litre, 40, null)]     // litres for a kg item
    public async Task InvalidLines_AreRejected(int quantity, MeasureUnit unit, int? unitPrice, int? lineTotal)
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _bazarService.CreateAsync(_aliceId, _messId,
            new CreateBazarRequest(null, Today, null,
                [new BazarLineRequest(_potatoId, null, null, quantity, unit, unitPrice, lineTotal)])));
    }

    [Fact]
    public async Task FutureDate_IsRejected()
    {
        await SetUpAsync();

        await Assert.ThrowsAsync<DomainException>(() => _bazarService.CreateAsync(_aliceId, _messId,
            new CreateBazarRequest(null, Today.AddDays(1), null,
                [new BazarLineRequest(_potatoId, null, null, 1, MeasureUnit.Kg, 40, null)])));
    }

    // ------------------------------------------------------------------ Approval

    [Fact]
    public async Task OnlyApprovedBazar_CountsInTheApprovedTotal()
    {
        await SetUpAsync();
        var entry = await AliceBuysAsync();

        var before = await _bazarService.ListMonthAsync(_bobId, _messId, 2026, 11);
        await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);
        var after = await _bazarService.ListMonthAsync(_bobId, _messId, 2026, 11);

        Assert.Equal((0m, 180m), (before.ApprovedTotal, before.PendingTotal));
        Assert.Equal((180m, 0m), (after.ApprovedTotal, after.PendingTotal));
    }

    [Fact]
    public async Task MemberCannotApprove_AndRejectNeedsAReason()
    {
        await SetUpAsync();
        var entry = await AliceBuysAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _bazarService.ApproveAsync(_bobId, _messId, entry.EntryId));
        await Assert.ThrowsAsync<DomainException>(
            () => _bazarService.RejectAsync(_managerId, _messId, entry.EntryId, new BazarDecisionRequest(null)));
    }

    [Fact]
    public async Task ApprovedBazar_UpdatesTheLastPriceHint()
    {
        await SetUpAsync();
        var entry = await AliceBuysAsync();
        await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);

        var catalog = await _catalogService.ListAsync(_aliceId, _messId, includeArchived: false);

        Assert.Equal(40m, catalog.Single(i => i.ItemId == _potatoId).LastUnitPrice);
    }

    // ------------------------------------------------------------------ Edit rights

    [Fact]
    public async Task Buyer_CanEditPending_ButNotApproved()
    {
        await SetUpAsync();
        var entry = await AliceBuysAsync();

        var edited = await _bazarService.UpdateAsync(_aliceId, _messId, entry.EntryId, PotatoUpdate(3));
        Assert.Equal(120m, edited.Total);

        await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);
        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => _bazarService.UpdateAsync(_aliceId, _messId, entry.EntryId, PotatoUpdate(4)));
    }

    [Fact]
    public async Task ManagerEdit_KeepsApproval_PermissionHolderEdit_SendsBackToPending()
    {
        await SetUpAsync();
        var entry = await AliceBuysAsync();
        await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);

        var byManager = await _bazarService.UpdateAsync(_managerId, _messId, entry.EntryId, PotatoUpdate(3));
        Assert.Equal(BazarStatus.Approved, byManager.Status);

        var request = await _permissionService.RequestAsync(
            _bobId, _messId, new RequestPermissionRequest(PermissionArea.Bazar, "Fix totals"));
        await _permissionService.GrantAsync(_managerId, _messId, request.PermissionId, new GrantPermissionRequest(null));

        var byBob = await _bazarService.UpdateAsync(_bobId, _messId, entry.EntryId, PotatoUpdate(2));
        Assert.Equal(BazarStatus.Pending, byBob.Status);
    }

    [Fact]
    public async Task OtherMember_CannotDelete_BuyerCanDeletePending()
    {
        await SetUpAsync();
        var entry = await AliceBuysAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _bazarService.DeleteAsync(_bobId, _messId, entry.EntryId));

        await _bazarService.DeleteAsync(_aliceId, _messId, entry.EntryId);
        Assert.Equal(0, _bazar.Count);
    }

    [Fact]
    public async Task RecordingForSomeoneElse_NeedsManagerOrPermission()
    {
        await SetUpAsync();
        var line = new BazarLineRequest(_potatoId, null, null, 1, MeasureUnit.Kg, 40, null);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => _bazarService.CreateAsync(
            _bobId, _messId, new CreateBazarRequest(_aliceMemberId, Today, null, [line])));

        var byManager = await _bazarService.CreateAsync(
            _managerId, _messId, new CreateBazarRequest(_aliceMemberId, Today, null, [line]));
        Assert.Equal("Alice", byManager.BuyerName);
    }

    [Fact]
    public async Task BazarChanges_AreAudited()
    {
        await SetUpAsync();
        var entry = await AliceBuysAsync();
        await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);

        var actions = _audit.Entries.Select(e => e.Action).ToList();
        Assert.Contains("BazarCreated", actions);
        Assert.Contains("BazarApproved", actions);
    }

    // ------------------------------------------------------------------ One spelling per item

    private Task<BazarEntryResponse> BuyAsync(string typedName, decimal price) =>
        _bazarService.CreateAsync(_aliceId, _messId, new CreateBazarRequest(
            null, Today, null, [new BazarLineRequest(null, typedName, ItemCategory.Grocery, 1, MeasureUnit.Kg, null, price)]));

    [Theory]
    [InlineData("RICE")]
    [InlineData("rice")]
    [InlineData("  RicE ")]
    public async Task TypedName_OfACatalogItem_IsStoredAsThatItem(string typed)
    {
        await SetUpAsync();

        var line = Assert.Single((await BuyAsync(typed, 80)).Lines);

        Assert.Equal("Rice", line.ItemName);
        Assert.NotNull(line.ItemId);
    }

    [Fact]
    public async Task NewName_IsTidied_AndLaterSpellingsReuseIt()
    {
        await SetUpAsync();

        var first = await BuyAsync("red   CHILLI ", 60);
        await _bazarService.ApproveAsync(_managerId, _messId, first.EntryId);
        var second = await BuyAsync("RED chilli", 40);

        Assert.Equal("Red Chilli", Assert.Single(first.Lines).ItemName);
        Assert.Equal("Red Chilli", Assert.Single(second.Lines).ItemName);
    }

    [Fact]
    public async Task ItemNameSuggestions_ListEachItemOnce_IgnoringCase()
    {
        await SetUpAsync();
        var entry = await BuyAsync("red chilli", 60);
        await _bazarService.ApproveAsync(_managerId, _messId, entry.EntryId);

        var names = await _catalogService.ListItemNamesAsync(_aliceId, _messId);

        Assert.Single(names, n => n.Name.Equals("Red Chilli", StringComparison.OrdinalIgnoreCase));
        Assert.Single(names, n => n.Name.Equals("Rice", StringComparison.OrdinalIgnoreCase));
    }
}
