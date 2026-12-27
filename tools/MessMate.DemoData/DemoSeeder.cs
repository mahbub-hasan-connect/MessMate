using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Bazar;
using MessMate.Application.Features.Bills;
using MessMate.Application.Features.Deposits;
using MessMate.Application.Features.Files;
using MessMate.Application.Features.Meals;
using MessMate.Application.Features.Messes;
using MessMate.Application.Features.Permissions;
using MessMate.Application.Features.Profiles;
using MessMate.Application.Features.Settlement;
using MessMate.Domain.Common;
using MessMate.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace MessMate.DemoData;

/// <summary>
/// Writes three made-up messes through the app's own services, so every record obeys the same rules as one typed
/// in the browser. All dates are counted from today: two past months and the current one up to today.
/// </summary>
internal sealed class DemoSeeder(IServiceProvider services, DemoClock clock)
{
    public const string MainMess = "Shapla House";
    public const string SecondMess = "Padma Boys Mess";
    public const string EmptyMess = "Notun Mess";

    private readonly Dictionary<DemoPerson, Guid> _users = [];

    private DateOnly Today => clock.Today;
    private DateOnly ThisMonth => new(Today.Year, Today.Month, 1);
    private DateOnly LastMonth => ThisMonth.AddMonths(-1);
    private DateOnly TwoMonthsAgo => ThisMonth.AddMonths(-2);

    /// <summary>A day of the current month, or today when that day has not come yet.</summary>
    private DateOnly ThisMonthDay(int day) => new(Today.Year, Today.Month, Math.Min(day, Today.Day));

    /// <summary>Writes everything. The caller wraps it in a transaction.</summary>
    public async Task SeedAsync()
    {
        await SeedMainMessAsync();
        await SeedSecondMessAsync();
        await SeedEmptyMessAsync();
        await SeedPeopleOutsideAsync();
        await SeedDocumentsAsync();
    }

    // ---------------------------------------------------------------- Shapla House: the full story

    private async Task SeedMainMessAsync()
    {
        clock.Set(TwoMonthsAgo, 9);
        var mess = await CreateMessAsync(DemoPeople.Manager, MainMess);
        await SeedCatalogAsync(mess);
        await Get<MessService>().UpdateSettingsAsync(mess.ManagerId, mess.Id, new UpdateMessSettingsRequest(new TimeOnly(22, 0), 6, 500, 0));

        foreach (var person in new[] { DemoPeople.CoHost, DemoPeople.CoHost2, DemoPeople.Member, DemoPeople.LowBalance, DemoPeople.RulesPending, DemoPeople.Left })
        {
            await JoinAsync(mess, person, rulesVersion: 1);
        }

        await Get<MessService>().SetCoHostAsync(mess.ManagerId, mess.Id, mess[DemoPeople.CoHost], new SetCoHostRequest(true));
        await Get<MessService>().SetCoHostAsync(mess.ManagerId, mess.Id, mess[DemoPeople.CoHost2], new SetCoHostRequest(true));

        await SeedFirstMonthAsync(mess);
        await SeedLastMonthAsync(mess);
        await SeedCurrentMonthAsync(mess);
    }

    /// <summary>Two months ago: everybody paid, the month is closed.</summary>
    private async Task SeedFirstMonthAsync(DemoMess mess)
    {
        var month = TwoMonthsAgo;
        clock.Set(month, 11);
        await BillAsync(mess, month, BillCategory.Rent, 26_000, "Flat rent", fixedShares:
        [
            new BillShareRequest(mess[DemoPeople.CoHost], 6_500), // master bed
            new BillShareRequest(mess[DemoPeople.Left], 2_500), // small room
        ]);
        await BillAsync(mess, month, BillCategory.Gas, 1_080, null);
        await BillAsync(mess, month, BillCategory.Electricity, 2_350.50m, "Does not divide evenly");
        await BillAsync(mess, month, BillCategory.Water, 700, null);
        await BillAsync(mess, month, BillCategory.Internet, 1_000, null);
        await BillAsync(mess, month, BillCategory.Cook, 6_000, null);

        await DepositEveryoneAsync(mess, month, 2_500);
        await SeedMealsAsync(mess, month);
        await SeedBazarTripsAsync(mess, month);

        clock.Set(month.AddDays(9), 20);
        foreach (var person in mess.People)
        {
            await PayBillsAsync(mess, person, month, null);
        }

        clock.Set(month.AddMonths(1), 10);
        await CloseAsync(mess, month);
    }

    /// <summary>Last month: one member left, one still owes rent, one settled to exactly zero; closed.</summary>
    private async Task SeedLastMonthAsync(DemoMess mess)
    {
        var month = LastMonth;
        clock.Set(month, 11);
        await Get<BillService>().CopyPreviousMonthAsync(mess.ManagerId, mess.Id, new CopyBillsRequest(month.Year, month.Month));
        await BillAsync(mess, month, BillCategory.EidBonus, 2_100, "Bonus for the cook");
        await BillAsync(mess, month, BillCategory.Miscellaneous, 430, "Light bulbs");
        await BillAsync(mess, month, BillCategory.Custom, 900, null, "Cleaning");

        await DepositEveryoneAsync(mess, month, 2_000, except: DemoPeople.CoHost2);
        mess.LastDay[DemoPeople.Left] = month.AddDays(19);
        await SeedMealsAsync(mess, month);

        clock.Set(month.AddDays(19), 21);
        await PayBillsAsync(mess, DemoPeople.Left, month, null);
        await Get<MessService>().RemoveMemberAsync(mess.ManagerId, mess.Id, mess[DemoPeople.Left]);
        await SeedBazarTripsAsync(mess, month);

        clock.Set(month.AddDays(21), 20);
        foreach (var person in mess.People.Where(p => p != DemoPeople.Left && p != DemoPeople.LowBalance))
        {
            await PayBillsAsync(mess, person, month, null);
        }

        await PayBillsAsync(mess, DemoPeople.LowBalance, month, 1_500, "Rest next month");

        // Their only deposit is exactly what they ate, so the closed month ends at ৳0.
        clock.Set(month.AddMonths(1).AddDays(-1), 22);
        await DepositToReachBalanceAsync(mess, DemoPeople.CoHost2, month, 0, "Settled up");

        clock.Set(month.AddMonths(1), 10);
        await CloseAsync(mess, month);
    }

    /// <summary>The current month up to today: something of every kind is waiting, due, rejected or low.</summary>
    private async Task SeedCurrentMonthAsync(DemoMess mess)
    {
        var month = ThisMonth;
        clock.Set(month, 11);
        await Get<BillService>().CopyPreviousMonthAsync(mess.ManagerId, mess.Id, new CopyBillsRequest(month.Year, month.Month));
        var wrongBill = await BillAsync(mess, month, BillCategory.Miscellaneous, 9_999, "Typed by mistake");
        await Get<BillService>().DeleteAsync(mess.ManagerId, mess.Id, wrongBill.BillId);

        // New rules: everybody accepts them except one member, who is asked at the next login.
        clock.Set(ThisMonthDay(2), 10);
        await Get<MessService>().PublishRulesAsync(mess.ManagerId, mess.Id, new PublishRulesRequest(
            $"{DefaultMessRules.Content}\n\nAdded this month: the main gate closes at 11:30 pm."));
        foreach (var person in new[] { DemoPeople.Manager, DemoPeople.CoHost, DemoPeople.CoHost2, DemoPeople.Member, DemoPeople.LowBalance })
        {
            await Get<MessService>().AcceptCurrentRulesAsync(_users[person], mess.Id);
        }

        // One comes in by code, one by a request that is approved.
        await JoinAsync(mess, DemoPeople.TwoMesses, rulesVersion: 2);
        clock.Set(ThisMonthDay(8), 12);
        await AskToJoinAsync(mess, DemoPeople.NewMember, "Sakib bhai told me a seat is free.");
        var request = (await Get<JoinRequestService>().ListPendingAsync(mess.ManagerId, mess.Id)).Single();
        clock.Set(ThisMonthDay(8), 18);
        await Get<JoinRequestService>().DecideAsync(mess.ManagerId, mess.Id, request.RequestId, approve: true);
        await AddMemberAsync(mess, DemoPeople.NewMember);

        await SeedMealsAsync(mess, month);
        await SeedBazarTripsAsync(mess, month);
        await SeedCurrentDepositsAsync(mess);
        await SeedCurrentPaymentsAsync(mess);
        await SeedUndecidedBazarAsync(mess);
        await SeedPermissionsAsync(mess);
        await SeedProfileChangesAsync(mess);

        // Going home for three days: planned by the member before the cut-off.
        clock.SetToNow();
        await Get<MealService>().SetMealsAsync(_users[DemoPeople.Member], mess.Id, new SetMealsRequest(null, Today.AddDays(2), Today.AddDays(4), 0));

        clock.Set(Today.AddDays(-1), 15);
        await AskToJoinAsync(mess, DemoPeople.Declined, "Any seat from next month?");
        var declined = (await Get<JoinRequestService>().ListPendingAsync(mess.ManagerId, mess.Id)).Single();
        await Get<JoinRequestService>().DecideAsync(mess.ManagerId, mess.Id, declined.RequestId, approve: false);
        await AskToJoinAsync(mess, DemoPeople.Waiting, "I study with Arif. Can I move in next week?");
        clock.SetToNow();
        await AskToJoinAsync(mess, DemoPeople.Waiting2, null);
    }

    private async Task SeedCurrentDepositsAsync(DemoMess mess)
    {
        var day = ThisMonthDay(3);
        clock.Set(day, 20);
        foreach (var (person, amount) in new[] { (DemoPeople.Manager, 2_500m), (DemoPeople.CoHost, 3_000m), (DemoPeople.CoHost2, 2_000m), (DemoPeople.Member, 2_000m), (DemoPeople.LowBalance, 300m), (DemoPeople.TwoMesses, 500m) })
        {
            await DepositAsync(mess, person, amount, day, null);
        }

        day = ThisMonthDay(15);
        clock.Set(day, 20);
        await DepositAsync(mess, DemoPeople.Member, 1_500, day, "bKash");
        var wrong = await DepositAsync(mess, DemoPeople.CoHost2, 5_000, day, "Typed by mistake");
        await Get<DepositService>().DeleteAsync(mess.ManagerId, mess.Id, wrong.DepositId);

        // Above zero but under the mess's warning limit of ৳500.
        clock.SetToNow();
        await DepositToReachBalanceAsync(mess, DemoPeople.RulesPending, ThisMonth, 300, null);
    }

    /// <summary>Paid, partly paid, overpaid and nothing paid.</summary>
    private async Task SeedCurrentPaymentsAsync(DemoMess mess)
    {
        clock.Set(ThisMonthDay(7), 20);
        await PayBillsAsync(mess, DemoPeople.Manager, ThisMonth, null);
        await PayBillsAsync(mess, DemoPeople.CoHost, ThisMonth, null, "Cash");
        await PayBillsAsync(mess, DemoPeople.CoHost2, ThisMonth, null);
        await PayBillsAsync(mess, DemoPeople.CoHost2, ThisMonth, 200, "Extra, for next month");
        await PayBillsAsync(mess, DemoPeople.TwoMesses, ThisMonth, null);

        clock.Set(ThisMonthDay(9), 20);
        await PayBillsAsync(mess, DemoPeople.Member, ThisMonth, 1_500, "First part");
        await PayBillsAsync(mess, DemoPeople.Member, ThisMonth, 1_000, "Second part, bKash");
        var wrong = await PayBillsAsync(mess, DemoPeople.LowBalance, ThisMonth, 500, "Typed by mistake");
        await Get<BillService>().DeletePaymentAsync(mess.ManagerId, mess.Id, wrong.PaymentId);
    }

    /// <summary>Bazar in every state besides plainly approved.</summary>
    private async Task SeedUndecidedBazarAsync(DemoMess mess)
    {
        var bazar = Get<BazarService>();
        var day = ThisMonthDay(18);
        clock.Set(day, 13);
        var rejected = await BazarAsync(mess, DemoPeople.LowBalance, day, "Memo lost", [Item("Beef", 4, MeasureUnit.Kg, total: 5_200)]);
        await bazar.RejectAsync(mess.ManagerId, mess.Id, rejected.EntryId, new BazarDecisionRequest("Price is too high and there is no memo."));

        // Rejected, corrected by the buyer, waiting again.
        var corrected = await BazarAsync(mess, DemoPeople.Member, day, null, [Item("Chicken", 3, MeasureUnit.Kg, total: 1_600)]);
        await bazar.RejectAsync(_users[DemoPeople.CoHost], mess.Id, corrected.EntryId, new BazarDecisionRequest("Please check the chicken price."));
        await bazar.UpdateAsync(_users[DemoPeople.Member], mess.Id, corrected.EntryId, new UpdateBazarRequest(day, "Corrected price", [Item("Chicken", 3, MeasureUnit.Kg, total: 600)]));

        // Approved, then changed by the co-host who bought it: needs a new approval.
        var changed = await BazarAsync(mess, DemoPeople.CoHost2, day, null, [Item("Eggs", 2, MeasureUnit.Dozen, 145)]);
        await bazar.ApproveAsync(mess.ManagerId, mess.Id, changed.EntryId);
        await bazar.UpdateAsync(_users[DemoPeople.CoHost2], mess.Id, changed.EntryId, new UpdateBazarRequest(day, "Three dozen, not two", [Item("Eggs", 3, MeasureUnit.Dozen, 145)]));

        var deleted = await BazarAsync(mess, DemoPeople.CoHost, day, "Entered twice", [Item("Bread", 2, MeasureUnit.Piece, 60)]);
        await bazar.DeleteAsync(_users[DemoPeople.CoHost], mess.Id, deleted.EntryId);

        clock.Set(Today, 9);
        await BazarAsync(mess, DemoPeople.Manager, Today, "Manager's own bazar also waits", [Item("Onion", 3, MeasureUnit.Kg, 85), Item("Potato", 5, MeasureUnit.Kg, 32)]);
        await BazarAsync(mess, DemoPeople.CoHost, Today, "The other co-host or the manager decides", [Item("Fish (Rui)", 2.5m, MeasureUnit.Kg, 360)]);
        await BazarAsync(mess, DemoPeople.NewMember, Today, null, [Item("Tea leaves", 200, MeasureUnit.Gram, total: 110), Item("Sugar", 1, MeasureUnit.Kg, 125)]);
    }

    /// <summary>Extra edit rights: asked, active, expired, refused and taken back.</summary>
    private async Task SeedPermissionsAsync(DemoMess mess)
    {
        var permissions = Get<PermissionService>();

        // Last month's permission ran out by itself; the same member has a new, active one.
        clock.Set(LastMonth.AddDays(4), 10);
        var expired = await AskPermissionAsync(mess, DemoPeople.Member, PermissionArea.Meals, "Manager is away for two days");
        await permissions.GrantAsync(mess.ManagerId, mess.Id, expired.PermissionId, new GrantPermissionRequest(clock.GetUtcNow().UtcDateTime.AddDays(2)));

        clock.Set(ThisMonthDay(5), 10);
        var revoked = await AskPermissionAsync(mess, DemoPeople.LowBalance, PermissionArea.Bazar, "I do the Friday bazar");
        await permissions.GrantAsync(mess.ManagerId, mess.Id, revoked.PermissionId, new GrantPermissionRequest(null));
        await permissions.RevokeAsync(mess.ManagerId, mess.Id, revoked.PermissionId);

        var refused = await AskPermissionAsync(mess, DemoPeople.RulesPending, PermissionArea.Meals, "To change my meals after 10 pm");
        await permissions.RejectAsync(mess.ManagerId, mess.Id, refused.PermissionId, new RejectPermissionRequest("Message me instead."));

        clock.SetToNow();
        var active = await AskPermissionAsync(mess, DemoPeople.Member, PermissionArea.Meals, "I will keep the meal sheet this month");
        await permissions.GrantAsync(mess.ManagerId, mess.Id, active.PermissionId, new GrantPermissionRequest(clock.GetUtcNow().UtcDateTime.AddDays(30)));
        await AskPermissionAsync(mess, DemoPeople.NewMember, PermissionArea.Utility, "I can collect the internet bill");
    }

    private async Task SeedProfileChangesAsync(DemoMess mess)
    {
        clock.Set(ThisMonthDay(6), 10);
        await DecideProfileChangeAsync(mess, DemoPeople.CoHost2, approve: true, p => p with { Institution = "Demo Bank Ltd." });
        await DecideProfileChangeAsync(mess, DemoPeople.LowBalance, approve: false, p => p with { FullName = "Imran K." });

        clock.Set(Today.AddDays(-1), 19);
        await Get<ProfileChangeService>().RequestAsync(_users[DemoPeople.Member], mess.Id, DemoPeople.ProfileOf(DemoPeople.Member) with
        {
            Phone = "01700000099",
            HomeAddress = "New demo house, Mymensingh",
        });
    }

    // ---------------------------------------------------------------- The other two messes

    /// <summary>Automatic meals, requests off, one month ready to close and one that cannot be closed yet.</summary>
    private async Task SeedSecondMessAsync()
    {
        clock.Set(TwoMonthsAgo, 9);
        var mess = await CreateMessAsync(DemoPeople.Manager2, SecondMess);
        await SeedCatalogAsync(mess);
        await Get<MessService>().UpdateSettingsAsync(mess.ManagerId, mess.Id, new UpdateMessSettingsRequest(new TimeOnly(20, 0), 10, 0, 2));
        await JoinAsync(mess, DemoPeople.Member2, rulesVersion: 1);

        foreach (var month in new[] { TwoMonthsAgo, LastMonth })
        {
            clock.Set(month, 11);
            await DepositEveryoneAsync(mess, month, 3_500);

            // Everyone has a fixed amount: 6,000 + 4,000 is the whole rent.
            await BillAsync(mess, month, BillCategory.Rent, 10_000, null, fixedShares:
            [
                new BillShareRequest(mess[DemoPeople.Manager2], 6_000),
                new BillShareRequest(mess[DemoPeople.Member2], 4_000),
            ]);
            clock.Set(month.AddDays(7), 14);
            await ApprovedBazarAsync(mess, DemoPeople.Member2, month.AddDays(7), [Item("Rice", 25, MeasureUnit.Kg, 72), Item("Chicken", 6, MeasureUnit.Kg, 195), Item("Soybean oil", 5, MeasureUnit.Litre, 178)]);

            // Meals are automatic (2 a day); these days are changed by hand.
            clock.Set(month.AddDays(12), 9);
            await Get<MealService>().SetMealsAsync(mess.ManagerId, mess.Id, new SetMealsRequest(mess[DemoPeople.Member2], month.AddDays(12), month.AddDays(14), 0));
            await Get<MealService>().SetMealsAsync(mess.ManagerId, mess.Id, new SetMealsRequest(null, month.AddDays(20), month.AddDays(20), 4.5m));
        }

        // This bazar was never decided, so last month cannot be closed.
        var lastDay = ThisMonth.AddDays(-1);
        clock.Set(lastDay, 20);
        await BazarAsync(mess, DemoPeople.Member2, lastDay, "Not decided yet", [Item("Lentils (dal)", 2, MeasureUnit.Kg, 135)]);

        await Get<JoinRequestService>().AllowAsync(mess.ManagerId, mess.Id, allow: false);
        clock.Set(ThisMonthDay(2), 12);
        await JoinAsync(mess, DemoPeople.TwoMesses, rulesVersion: 1);

        // This month: more bazar than deposits, and no bills yet ("copy last month" can be tried).
        await DepositAsync(mess, DemoPeople.Member2, 1_000, ThisMonthDay(2), null);
        await ApprovedBazarAsync(mess, DemoPeople.Manager2, ThisMonthDay(2), [Item("Rice", 25, MeasureUnit.Kg, 74), Item("Lentils (dal)", 3, MeasureUnit.Kg, 135)]);
    }

    private async Task SeedEmptyMessAsync()
    {
        clock.SetToNow();
        await CreateMessAsync(DemoPeople.NewManager, EmptyMess);
    }

    private async Task SeedPeopleOutsideAsync()
    {
        clock.SetToNow();
        await CreateUserAsync(DemoPeople.NoMess);
        await CreateAccountAsync(DemoPeople.NoProfile);
    }

    /// <summary>All four kinds and all three file types for one member; one file for another; none for the rest.</summary>
    private async Task SeedDocumentsAsync()
    {
        clock.SetToNow();
        await UploadAsync(DemoPeople.Member, DocumentKind.Nid, "sample-nid.png");
        await UploadAsync(DemoPeople.Member, DocumentKind.JobIdCard, "sample-job-id.jpg");
        await UploadAsync(DemoPeople.Member, DocumentKind.BirthCertificate, "sample-document.pdf");
        await UploadAsync(DemoPeople.Member, DocumentKind.StudentIdCard, "sample-document.pdf");
        await UploadAsync(DemoPeople.CoHost, DocumentKind.Nid, "sample-nid.png");
    }

    // ---------------------------------------------------------------- Meals and bazar of a month

    /// <summary>Daily counts for everyone up to today: half meals, guests, skipped days and a trip home.</summary>
    private async Task SeedMealsAsync(DemoMess mess, DateOnly month)
    {
        decimal[] usual = [2, 2.5m, 2, 1.5m, 3, 2, 1, 2, 2.5m, 0.5m, 2, 3];
        var end = month.AddMonths(1).AddDays(-1);
        for (var date = month; date <= end && date <= Today; date = date.AddDays(1))
        {
            clock.Set(date, 21);
            var entries = mess.People
                .Where(p => mess.JoinedOn[p] <= date && date <= mess.LastDay.GetValueOrDefault(p, DateOnly.MaxValue))
                .Select(p =>
                {
                    var number = mess.People.IndexOf(p);
                    var count = p == DemoPeople.TwoMesses ? 0 // eats in the other mess
                        : p == DemoPeople.CoHost && date.Day is >= 10 and <= 12 ? 0 // went home
                        : p == DemoPeople.Manager && date.Day == 14 ? 6 // guests
                        : usual[(date.Day + (number * 5)) % usual.Length];
                    return new DayMealEntry(mess[p], count);
                })
                .ToList();
            await Get<MealService>().SetDayAsync(mess.ManagerId, mess.Id, new SetDayMealsRequest(date, entries));
        }
    }

    /// <summary>Approved shopping trips covering every category and unit.</summary>
    private async Task SeedBazarTripsAsync(DemoMess mess, DateOnly month)
    {
        (int Day, DemoPerson Buyer, BazarLineRequest[] Lines)[] trips =
        [
            (1, DemoPeople.Manager, [Item("Rice", 25, MeasureUnit.Kg, 74), Item("Soybean oil", 5, MeasureUnit.Litre, 178), Item("Salt", 1, MeasureUnit.Kg, 42), Item("Lentils (dal)", 2, MeasureUnit.Kg, 135)]),
            (3, DemoPeople.CoHost, [Item("Chicken", 3.5m, MeasureUnit.Kg, 195), Item("Onion", 3, MeasureUnit.Kg, 85), Item("Green chili", 250, MeasureUnit.Gram, total: 35), Item("Eggs", 18, MeasureUnit.Piece, total: 216)]),
            (6, DemoPeople.Member, [Item("Fish (Pangas)", 3, MeasureUnit.Kg, 190), Item("Potato", 5, MeasureUnit.Kg, 32), Item("Cauliflower", 3, MeasureUnit.Piece, 45)]),
            (9, DemoPeople.CoHost2, [Item("Turmeric powder", 200, MeasureUnit.Gram, total: 70), Item("Chili powder", 200, MeasureUnit.Gram, total: 95), Item("Mustard oil", 500, MeasureUnit.Millilitre, total: 150), Item("Garlic", 1, MeasureUnit.Kg, 220)]),
            (12, DemoPeople.LowBalance, [Item("Beef", 2, MeasureUnit.Kg, 760), Item("Tomato", 2, MeasureUnit.Kg, 70), Item("Lemon", 1, MeasureUnit.Dozen, total: 60)]),
            (15, DemoPeople.Manager, [Item("Rice", 15, MeasureUnit.Kg, 74), Item("Eggs", 3, MeasureUnit.Dozen, 145), Item("Dishwashing soap", 2, MeasureUnit.Piece, 45)]),
            // Names that are not in the item list, typed in different ways: the app keeps one spelling.
            (17, DemoPeople.CoHost, [Item("SHUTKI", 500, MeasureUnit.Gram, total: 450), Item("Biscuits", 6, MeasureUnit.Piece, 25)]),
            (20, DemoPeople.Member, [Item("shutki", 250, MeasureUnit.Gram, total: 230), Item("Fish (Tilapia)", 3, MeasureUnit.Kg, 210), Item("Leafy greens", 2, MeasureUnit.Kg, 60)]),
            (23, DemoPeople.RulesPending, [Item("Chicken", 4, MeasureUnit.Kg, 198), Item("Puffed rice (muri)", 1, MeasureUnit.Kg, 95), Item("Onion", 2, MeasureUnit.Kg, 88)]),
            (26, DemoPeople.CoHost2, [Item("Fish (Rui)", 3, MeasureUnit.Kg, 360), Item("Pumpkin", 3, MeasureUnit.Kg, 40)]),
        ];

        foreach (var (day, buyer, lines) in trips)
        {
            var date = month.AddDays(day - 1);
            if (date > Today)
            {
                break;
            }

            clock.Set(date, 12);
            await ApprovedBazarAsync(mess, buyer, date, lines);
        }
    }

    private async Task SeedCatalogAsync(DemoMess mess)
    {
        var catalog = Get<CatalogService>();
        await catalog.AddDefaultsAsync(mess.ManagerId, mess.Id);
        var added = await catalog.AddAsync(mess.ManagerId, mess.Id, new CatalogItemRequest("Noodles", ItemCategory.Snacks, MeasureUnit.Piece));
        await catalog.UpdateAsync(mess.ManagerId, mess.Id, added.ItemId, new CatalogItemRequest("Instant noodles", ItemCategory.Snacks, MeasureUnit.Piece));
        var archived = await catalog.AddAsync(mess.ManagerId, mess.Id, new CatalogItemRequest("Ghee", ItemCategory.Grocery, MeasureUnit.Kg));
        await catalog.ArchiveAsync(mess.ManagerId, mess.Id, archived.ItemId);
    }

    // ---------------------------------------------------------------- Small steps

    /// <summary>A mess being filled: its manager and the member ids of the people in it, in joining order.</summary>
    private sealed class DemoMess(Guid id, string joinCode, Guid managerId)
    {
        private readonly Dictionary<DemoPerson, Guid> _memberIds = [];

        public Guid Id => id;
        public string JoinCode => joinCode;
        public Guid ManagerId => managerId;
        public List<DemoPerson> People { get; } = [];
        public Dictionary<DemoPerson, DateOnly> JoinedOn { get; } = [];
        public Dictionary<DemoPerson, DateOnly> LastDay { get; } = [];
        public Guid this[DemoPerson person] => _memberIds[person];

        public void Add(DemoPerson person, Guid memberId, DateOnly joinedOn)
        {
            _memberIds[person] = memberId;
            JoinedOn[person] = joinedOn;
            People.Add(person);
        }
    }

    private T Get<T>() where T : notnull => services.GetRequiredService<T>();

    private DateOnly ClockDate() => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(TimeSpan.FromHours(6)).DateTime);

    private async Task<Guid> CreateAccountAsync(DemoPerson person)
    {
        var account = await Get<IUserAccountService>().CreateAsync(person.Email, DemoPeople.Password);
        if (!account.Succeeded)
        {
            throw new InvalidOperationException($"{person.Email}: {string.Join(" ", account.Errors)}");
        }

        return _users[person] = account.UserId;
    }

    private async Task<Guid> CreateUserAsync(DemoPerson person)
    {
        var userId = await CreateAccountAsync(person);
        await Get<ProfileService>().SubmitAsync(userId, DemoPeople.ProfileOf(person));
        return userId;
    }

    private async Task<DemoMess> CreateMessAsync(DemoPerson manager, string name)
    {
        var userId = await CreateUserAsync(manager);
        var created = await Get<MessService>().CreateAsync(userId, new CreateMessRequest(name));
        var mess = new DemoMess(created.MessId, created.JoinCode!, userId);
        mess.Add(manager, created.MyMemberId, ClockDate());
        await Get<MessService>().AcceptCurrentRulesAsync(userId, mess.Id);
        return mess;
    }

    private async Task JoinAsync(DemoMess mess, DemoPerson person, int rulesVersion)
    {
        if (!_users.ContainsKey(person))
        {
            await CreateUserAsync(person);
        }

        var joined = await Get<MessService>().JoinAsync(_users[person], new JoinMessRequest(mess.JoinCode, rulesVersion));
        mess.Add(person, joined.MemberId, ClockDate());
    }

    private async Task AskToJoinAsync(DemoMess mess, DemoPerson person, string? note)
    {
        await CreateUserAsync(person);
        await Get<JoinRequestService>().RequestAsync(_users[person], new RequestToJoinRequest(mess.Id, note, 2));
    }

    private async Task AddMemberAsync(DemoMess mess, DemoPerson person)
    {
        var details = await Get<MessService>().GetDetailsAsync(_users[person], mess.Id);
        mess.Add(person, details.MyMemberId, ClockDate());
    }

    private Task<BillResponse> BillAsync(
        DemoMess mess,
        DateOnly date,
        BillCategory category,
        decimal amount,
        string? note,
        string? customName = null,
        IReadOnlyList<BillShareRequest>? fixedShares = null) =>
        Get<BillService>().RecordAsync(mess.ManagerId, mess.Id, new RecordBillRequest(category, amount, date, note, fixedShares, customName));

    /// <summary>Records a rent and bills payment today (clock time); no amount pays everything that is due.</summary>
    private Task<BillPaymentResponse> PayBillsAsync(DemoMess mess, DemoPerson person, DateOnly month, decimal? amount, string? note = null) =>
        Get<BillService>().RecordPaymentAsync(
            mess.ManagerId, mess.Id, new RecordBillPaymentRequest(mess[person], month.Year, month.Month, amount, ClockDate(), note));

    private Task<DepositResponse> DepositAsync(DemoMess mess, DemoPerson person, decimal amount, DateOnly date, string? note) =>
        Get<DepositService>().RecordAsync(mess.ManagerId, mess.Id, new RecordDepositRequest(mess[person], amount, date, note));

    private async Task DepositEveryoneAsync(DemoMess mess, DateOnly date, decimal amount, DemoPerson? except = null)
    {
        foreach (var person in mess.People.Where(p => p != except))
        {
            await DepositAsync(mess, person, amount, date, null);
        }
    }

    /// <summary>One deposit that brings a member's meal balance to exactly the wanted amount.</summary>
    private async Task DepositToReachBalanceAsync(DemoMess mess, DemoPerson person, DateOnly month, decimal balance, string? note)
    {
        var settlement = await Get<SettlementService>().GetAsync(mess.ManagerId, mess.Id, month.Year, month.Month);
        var now = settlement.Members.Single(m => m.MemberId == mess[person]).Balance;
        await DepositAsync(mess, person, balance - now, ClockDate(), note);
    }

    private Task CloseAsync(DemoMess mess, DateOnly month) =>
        Get<SettlementService>().CloseMonthAsync(mess.ManagerId, mess.Id, new CloseMonthRequest(month.Year, month.Month));

    private static BazarLineRequest Item(string name, decimal quantity, MeasureUnit unit, decimal? price = null, decimal? total = null) =>
        new(null, name, ItemCategory.FishAndMeat, quantity, unit, price, total);

    private Task<BazarEntryResponse> BazarAsync(DemoMess mess, DemoPerson buyer, DateOnly date, string? note, IReadOnlyList<BazarLineRequest> lines) =>
        Get<BazarService>().CreateAsync(_users[buyer], mess.Id, new CreateBazarRequest(null, date, note, lines));

    private async Task ApprovedBazarAsync(DemoMess mess, DemoPerson buyer, DateOnly date, IReadOnlyList<BazarLineRequest> lines)
    {
        var entry = await BazarAsync(mess, buyer, date, null, lines);
        await Get<BazarService>().ApproveAsync(mess.ManagerId, mess.Id, entry.EntryId);
    }

    private Task<PermissionResponse> AskPermissionAsync(DemoMess mess, DemoPerson person, PermissionArea area, string reason) =>
        Get<PermissionService>().RequestAsync(_users[person], mess.Id, new RequestPermissionRequest(area, reason));

    private async Task DecideProfileChangeAsync(DemoMess mess, DemoPerson person, bool approve, Func<SubmitProfileRequest, SubmitProfileRequest> change)
    {
        var service = Get<ProfileChangeService>();
        var asked = await service.RequestAsync(_users[person], mess.Id, change(DemoPeople.ProfileOf(person)));
        await service.DecideAsync(mess.ManagerId, mess.Id, asked.PendingChange!.RequestId, approve);
    }

    private async Task UploadAsync(DemoPerson person, DocumentKind kind, string sample)
    {
        await using var file = typeof(DemoSeeder).Assembly.GetManifestResourceStream(sample)
            ?? throw new InvalidOperationException($"Sample file '{sample}' is missing.");
        await Get<ProfileDocumentService>().UploadDocumentAsync(_users[person], kind, new FileUpload(sample, file.Length, file));
    }
}
