using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Features.Bazar;

/// <summary>
/// Bazar (shopping) entries: record, edit, delete, and the Manager's approval (FR-BAZ-03 to 10).
/// </summary>
/// <remarks>
/// Who may do what:
/// <list type="bullet">
/// <item>Any active member records their own bazar (today or earlier, in an open month).</item>
/// <item>The buyer may edit or delete their entry until the Manager approves it.</item>
/// <item>The Manager, a co-host, or a member with an active <b>Bazar</b> permission may record for
/// others and edit or delete any entry in an open month (FR-PERM-02).</item>
/// <item>The Manager or a co-host approves or rejects. A co-host cannot decide on bazar they bought
/// themselves, so nobody but the Manager approves their own spending. An edit by anyone but the Manager
/// sends the entry back to Pending, so nothing changes after approval without a fresh approval.</item>
/// </list>
/// Every change is written to the audit log in the same save (FR-SYS-01).
/// </remarks>
public sealed class BazarService(
    IMessRepository messRepository,
    IMonthRepository monthRepository,
    IBazarRepository bazarRepository,
    ICatalogRepository catalogRepository,
    IEditPermissionRepository permissionRepository,
    IAuditLogRepository auditLog,
    IMemberProfileRepository profileRepository,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Records a new bazar entry; it waits for the Manager's approval.</summary>
    public async Task<BazarEntryResponse> CreateAsync(
        Guid userId,
        Guid messId,
        CreateBazarRequest request,
        CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var caller = MessAccess.RequireActiveMember(mess, userId);
        var buyer = request.BuyerMemberId is { } buyerId ? mess.GetMember(buyerId) : caller;

        if (buyer.Id != caller.Id && !await HasEditRightsAsync(caller, cancellationToken))
        {
            throw new ForbiddenAccessException(
                "Only the Manager, a co-host, or a member with Bazar edit permission can record bazar for someone else.");
        }

        EnsureValidDate(buyer, request.Date);

        var month = await monthRepository.GetOrOpenAsync(messId, request.Date.Year, request.Date.Month, cancellationToken);
        var drafts = await BuildDraftsAsync(messId, request.Lines, cancellationToken);
        var entry = BazarEntry.Create(month, buyer.Id, request.Date, request.Note, drafts);

        bazarRepository.Add(entry);
        var buyerName = await BuyerNameAsync(mess, entry, cancellationToken);
        Audit(entry, userId, "BazarCreated", null, Describe(entry, buyerName));

        await bazarRepository.SaveChangesAsync(cancellationToken);
        return BazarEntryResponse.From(entry, buyerName);
    }

    /// <summary>Replaces an entry's date, note and lines (see the class remarks for who may).</summary>
    public async Task<BazarEntryResponse> UpdateAsync(
        Guid userId,
        Guid messId,
        Guid entryId,
        UpdateBazarRequest request,
        CancellationToken cancellationToken = default)
    {
        var (mess, caller, entry, month) = await LoadForChangeAsync(userId, messId, entryId, cancellationToken);
        var isManager = caller.Role == MemberRole.Manager;

        var buyer = mess.GetMember(entry.BuyerMemberId);
        EnsureValidDate(buyer, request.Date);

        var buyerName = await BuyerNameAsync(mess, entry, cancellationToken);
        var before = Describe(entry, buyerName);

        var drafts = await BuildDraftsAsync(messId, request.Lines, cancellationToken);
        entry.Replace(month, request.Date, request.Note, drafts);

        if (!isManager)
        {
            entry.ResubmitForApproval();
        }

        Audit(entry, userId, "BazarUpdated", before, Describe(entry, buyerName));

        await bazarRepository.SaveChangesAsync(cancellationToken);
        return BazarEntryResponse.From(entry, buyerName);
    }

    /// <summary>Deletes an entry (see the class remarks for who may). The month must still be open.</summary>
    public async Task DeleteAsync(Guid userId, Guid messId, Guid entryId, CancellationToken cancellationToken = default)
    {
        var (mess, _, entry, month) = await LoadForChangeAsync(userId, messId, entryId, cancellationToken);
        entry.EnsureMonth(month);

        var buyerName = await BuyerNameAsync(mess, entry, cancellationToken);
        Audit(entry, userId, "BazarDeleted", Describe(entry, buyerName), null);

        bazarRepository.Remove(entry);
        await bazarRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Approves a pending entry so it counts in the meal rate (Manager, or a co-host for others' bazar).</summary>
    public Task<BazarEntryResponse> ApproveAsync(Guid userId, Guid messId, Guid entryId, CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, entryId, "BazarApproved", (entry, month) => entry.Approve(month, userId), cancellationToken);

    /// <summary>Rejects a pending entry with a reason (Manager, or a co-host for others' bazar).</summary>
    public Task<BazarEntryResponse> RejectAsync(
        Guid userId,
        Guid messId,
        Guid entryId,
        BazarDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(userId, messId, entryId, "BazarRejected", (entry, month) => entry.Reject(month, userId, request.Note!), cancellationToken);

    /// <summary>One entry with its lines. Any active member may view it.</summary>
    public async Task<BazarEntryResponse> GetAsync(Guid userId, Guid messId, Guid entryId, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var entry = await LoadEntryAsync(messId, entryId, cancellationToken);
        return BazarEntryResponse.From(entry, await BuyerNameAsync(mess, entry, cancellationToken));
    }

    /// <summary>
    /// A month's bazar list, newest first, with approved and pending totals.
    /// Visible to every active member (FR-PERM-02).
    /// </summary>
    public async Task<BazarMonthResponse> ListMonthAsync(
        Guid userId,
        Guid messId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
        {
            throw new DomainException("Invalid month.");
        }

        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireActiveMember(mess, userId);

        var period = await monthRepository.FindAsync(messId, year, month, cancellationToken);
        IReadOnlyList<BazarEntry> entries = period is null
            ? []
            : await bazarRepository.ListByMonthAsync(period.Id, cancellationToken);

        var userIdByMember = mess.Members.ToDictionary(m => m.Id, m => m.UserId);
        var names = await profileRepository.GetNamesAsync(entries.Select(e => userIdByMember[e.BuyerMemberId]), cancellationToken);

        return new BazarMonthResponse(
            year,
            month,
            entries.Where(e => e.Status == BazarStatus.Approved).Sum(e => e.Total),
            entries.Where(e => e.Status == BazarStatus.Pending).Sum(e => e.Total),
            entries
                .OrderByDescending(e => e.Date)
                .ThenByDescending(e => e.CreatedAtUtc)
                .Select(e => BazarEntryResponse.From(e, names[userIdByMember[e.BuyerMemberId]]))
                .ToList());
    }

    // ---------------------------------------------------------------- Helpers

    /// <summary>Shared approve / reject flow for the Manager and co-hosts.</summary>
    private async Task<BazarEntryResponse> DecideAsync(
        Guid userId,
        Guid messId,
        Guid entryId,
        string action,
        Action<BazarEntry, MonthPeriod> decision,
        CancellationToken cancellationToken)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var caller = MessAccess.RequireActiveMember(mess, userId);
        if (caller.Role != MemberRole.Manager && !caller.IsCoHost)
        {
            throw new ForbiddenAccessException("Only the Manager or a co-host can approve or reject bazar.");
        }

        var entry = await LoadEntryAsync(messId, entryId, cancellationToken);
        if (caller.Role != MemberRole.Manager && entry.BuyerMemberId == caller.Id)
        {
            throw new ForbiddenAccessException("You cannot approve or reject your own bazar. The Manager or another co-host decides on it.");
        }

        var month = await LoadMonthAsync(entry, cancellationToken);

        var before = entry.Status.ToString();
        decision(entry, month);

        var buyerName = await BuyerNameAsync(mess, entry, cancellationToken);
        Audit(entry, userId, action, before, $"{entry.Status}: {Describe(entry, buyerName)}{(entry.DecisionNote is null ? string.Empty : $" — {entry.DecisionNote}")}");

        await bazarRepository.SaveChangesAsync(cancellationToken);
        return BazarEntryResponse.From(entry, buyerName);
    }

    /// <summary>Loads an entry for edit/delete and checks the caller may change it.</summary>
    private async Task<(Mess Mess, MessMember Caller, BazarEntry Entry, MonthPeriod Month)> LoadForChangeAsync(
        Guid userId,
        Guid messId,
        Guid entryId,
        CancellationToken cancellationToken)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var caller = MessAccess.RequireActiveMember(mess, userId);
        var entry = await LoadEntryAsync(messId, entryId, cancellationToken);

        var isBuyersOwnUnapproved = entry.BuyerMemberId == caller.Id && entry.Status != BazarStatus.Approved;
        if (!isBuyersOwnUnapproved && !await HasEditRightsAsync(caller, cancellationToken))
        {
            throw new ForbiddenAccessException(entry.BuyerMemberId == caller.Id
                ? "This bazar is already approved. Ask the Manager to change it, or request Bazar edit permission."
                : "Only the buyer, the Manager, a co-host, or a member with Bazar edit permission can change this bazar.");
        }

        return (mess, caller, entry, await LoadMonthAsync(entry, cancellationToken));
    }

    private async Task<bool> HasEditRightsAsync(MessMember caller, CancellationToken cancellationToken) =>
        caller.Role == MemberRole.Manager
        || caller.IsCoHost
        || await permissionRepository.HasActivePermissionAsync(
            caller.MessId, caller.Id, PermissionArea.Bazar, NowUtc, cancellationToken);

    private async Task<BazarEntry> LoadEntryAsync(Guid messId, Guid entryId, CancellationToken cancellationToken)
    {
        var entry = await bazarRepository.FindByIdAsync(entryId, cancellationToken);
        return entry is not null && entry.MessId == messId
            ? entry
            : throw new NotFoundException("Bazar entry not found.");
    }

    private async Task<MonthPeriod> LoadMonthAsync(BazarEntry entry, CancellationToken cancellationToken) =>
        await monthRepository.FindByIdAsync(entry.MonthPeriodId, cancellationToken)
        ?? throw new InvalidOperationException("A bazar entry's month is missing.");

    /// <summary>Bazar happens on or before today, while the buyer lived in the mess.</summary>
    private void EnsureValidDate(MessMember buyer, DateOnly date)
    {
        if (date > LocalTime.Today(timeProvider))
        {
            throw new DomainException("A bazar date cannot be in the future.");
        }

        if (buyer.JoinedAtUtc is not { } joinedUtc || date < LocalTime.ToLocalDate(joinedUtc))
        {
            throw new DomainException("The buyer had not moved in on that date.");
        }

        if (buyer.LeftAtUtc is { } leftUtc && date > LocalTime.ToLocalDate(leftUtc))
        {
            throw new DomainException("The buyer had already left on that date.");
        }
    }

    /// <summary>
    /// Turns request lines into drafts, filling name, category and base unit from the catalog.
    /// A typed name is matched to a known item ignoring case and spaces, so "RICE", "rice" and
    /// " RicE " all become the same item and charts never split one item into several.
    /// </summary>
    private async Task<IReadOnlyCollection<BazarLineDraft>> BuildDraftsAsync(
        Guid messId,
        IReadOnlyList<BazarLineRequest>? lines,
        CancellationToken cancellationToken)
    {
        if (lines is null || lines.Count == 0)
        {
            throw new DomainException("A bazar entry needs at least one line.");
        }

        var catalogItems = await catalogRepository.ListAsync(messId, cancellationToken);
        var catalog = catalogItems.ToDictionary(i => i.Id);
        var catalogByName = catalogItems
            .GroupBy(i => ItemNames.Key(i.Name))
            .ToDictionary(g => g.Key, g => g.OrderBy(i => i.IsArchived).First());
        var usedNames = await UsedCustomNamesAsync(messId, cancellationToken);

        return lines.Select(line =>
        {
            if (line.ItemId is { } itemId)
            {
                if (!catalog.TryGetValue(itemId, out var item))
                {
                    throw new DomainException("An item is not in this mess's catalog.");
                }

                if (!string.IsNullOrWhiteSpace(line.CustomItemName))
                {
                    throw new DomainException($"Give either a catalog item or a custom name, not both ('{item.Name}').");
                }

                return FromCatalog(item, line);
            }

            if (string.IsNullOrWhiteSpace(line.CustomItemName))
            {
                throw new DomainException("Each line needs a catalog item or a custom item name.");
            }

            var key = ItemNames.Key(line.CustomItemName);

            // A typed name that is really a catalog item is stored as that item.
            if (catalogByName.TryGetValue(key, out var known))
            {
                return FromCatalog(known, line);
            }

            // Otherwise keep the spelling the mess already uses, or tidy a brand-new name.
            var name = usedNames.GetValueOrDefault(key) ?? ItemNames.Canonical(line.CustomItemName);

            // A one-off item is tracked in the base unit of whatever unit was typed (500 g → kg).
            return new BazarLineDraft(
                null,
                name,
                line.CustomCategory ?? ItemCategory.Others,
                line.Quantity,
                line.Unit,
                Units.BaseOf(line.Unit),
                line.UnitPrice,
                line.LineTotal);
        }).ToList();
    }

    private static BazarLineDraft FromCatalog(CatalogItem item, BazarLineRequest line) =>
        new(item.Id, item.Name, item.Category, line.Quantity, line.Unit, item.BaseUnit, line.UnitPrice, line.LineTotal);

    /// <summary>Name key → spelling of custom (non-catalog) items on approved bazar of the last year, newest spelling first.</summary>
    private async Task<Dictionary<string, string>> UsedCustomNamesAsync(Guid messId, CancellationToken cancellationToken)
    {
        var since = LocalTime.Today(timeProvider).AddDays(-CatalogService.ItemNameLookbackDays);
        var names = new Dictionary<string, string>();

        foreach (var line in (await bazarRepository.ListApprovedSinceAsync(messId, since, cancellationToken))
                     .OrderByDescending(e => e.Date)
                     .ThenByDescending(e => e.CreatedAtUtc)
                     .SelectMany(e => e.Lines)
                     .Where(l => l.ItemId is null))
        {
            names.TryAdd(ItemNames.Key(line.ItemName), line.ItemName);
        }

        return names;
    }

    private async Task<string> BuyerNameAsync(Mess mess, BazarEntry entry, CancellationToken cancellationToken)
    {
        var buyerUserId = mess.GetMember(entry.BuyerMemberId).UserId;
        return (await profileRepository.GetNamesAsync([buyerUserId], cancellationToken))[buyerUserId];
    }

    private void Audit(BazarEntry entry, Guid userId, string action, string? before, string? after) =>
        auditLog.Add(AuditLog.Record(entry.MessId, userId, nameof(BazarEntry), entry.Id, action, before, after, NowUtc));

    private static string Describe(BazarEntry entry, string buyerName) =>
        $"{buyerName}, {entry.Date:yyyy-MM-dd}: ৳{entry.Total:0.00} ({entry.Lines.Count} items)";
}
