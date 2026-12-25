using MessMate.Application.Common;
using MessMate.Application.Common.Exceptions;
using MessMate.Application.Common.Interfaces;
using MessMate.Application.Features.Profiles;
using MessMate.Domain.Common;
using MessMate.Domain.Entities;

namespace MessMate.Application.Features.Messes;

/// <summary>
/// Joining without a link or code: find the mess by its Manager, send a request, and the Manager
/// approves or declines it. Until then the person is not a member and sees nothing of the mess.
/// </summary>
public sealed class JoinRequestService(
    IMessRepository messRepository,
    IMemberProfileRepository profileRepository,
    IUserAccountService accounts,
    TimeProvider timeProvider)
{
    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>
    /// Messes whose Manager has exactly this phone number or email. There is no search by mess name,
    /// so outsiders cannot browse messes.
    /// </summary>
    /// <exception cref="NotFoundException">When no Manager has this number or email.</exception>
    /// <exception cref="DomainException">When the Manager takes no requests.</exception>
    public async Task<IReadOnlyList<JoinPreviewResponse>> FindByManagerAsync(string contact, CancellationToken cancellationToken = default)
    {
        var managed = new List<Mess>();
        foreach (var userId in await FindUserIdsAsync(contact.Trim(), cancellationToken))
        {
            var messes = await messRepository.FindByMemberUserIdAsync(userId, cancellationToken);
            managed.AddRange(messes.Where(m => m.Manager?.UserId == userId));
        }

        if (managed.Count == 0)
        {
            throw new NotFoundException("No mess found with this number or email. Check it, or ask your manager for the invite link.");
        }

        var open = managed.Where(m => m.AcceptsJoinRequests).ToList();
        if (open.Count == 0)
        {
            throw new DomainException("This mess takes no requests now. Ask the manager for the invite link.");
        }

        var names = await profileRepository.GetNamesAsync(open.Select(m => m.Manager!.UserId), cancellationToken);
        return open.Select(m => JoinPreviewResponse.From(m, names[m.Manager!.UserId])).ToList();
    }

    /// <summary>Checks a request without sending it, so sign-up can fail before an account is created.</summary>
    public async Task EnsureCanRequestAsync(RequestToJoinRequest request, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(request.MessId, cancellationToken);
        mess.RequestToJoin(Guid.Empty, request.Note, request.AcceptedRulesVersion, NowUtc);
    }

    /// <summary>Sends the caller's request to the Manager. One open request at a time.</summary>
    public async Task<MyJoinRequestResponse> RequestAsync(Guid userId, RequestToJoinRequest request, CancellationToken cancellationToken = default)
    {
        if (await profileRepository.FindByUserIdAsync(userId, cancellationToken) is null)
        {
            throw new DomainException("Submit your personal profile before joining a mess.");
        }

        var latest = await messRepository.FindLatestJoinRequestAsync(userId, cancellationToken);
        if (latest?.Status == JoinRequestStatus.Pending)
        {
            throw new DomainException("You already have a request waiting for a manager. Cancel it before sending another one.");
        }

        var mess = await messRepository.GetRequiredAsync(request.MessId, cancellationToken);
        var joinRequest = mess.RequestToJoin(userId, request.Note, request.AcceptedRulesVersion, NowUtc);
        messRepository.AddJoinRequest(joinRequest);
        await messRepository.SaveChangesAsync(cancellationToken);
        return await ToMineAsync(joinRequest, mess, cancellationToken);
    }

    /// <summary>The caller's latest request if it is waiting or was turned down, otherwise null.</summary>
    public async Task<MyJoinRequestResponse?> GetMineAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var latest = await messRepository.FindLatestJoinRequestAsync(userId, cancellationToken);
        if (latest is null || latest.Status == JoinRequestStatus.Approved)
        {
            return null;
        }

        var mess = await messRepository.GetRequiredAsync(latest.MessId, cancellationToken);
        return await ToMineAsync(latest, mess, cancellationToken);
    }

    /// <summary>Takes back the caller's waiting request. Does nothing when there is none.</summary>
    public async Task CancelMineAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var latest = await messRepository.FindLatestJoinRequestAsync(userId, cancellationToken);
        if (latest?.Status == JoinRequestStatus.Pending)
        {
            messRepository.RemoveJoinRequest(latest);
            await messRepository.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>Requests waiting for a decision, oldest first (Manager only).</summary>
    public async Task<IReadOnlyList<JoinRequestResponse>> ListPendingAsync(Guid userId, Guid messId, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);

        var pending = await messRepository.ListPendingJoinRequestsAsync(messId, cancellationToken);
        var userIds = pending.Select(r => r.UserId).ToList();
        var profiles = (await profileRepository.FindByUserIdsAsync(userIds, cancellationToken)).ToDictionary(p => p.UserId);
        var emails = await accounts.GetEmailsAsync(userIds, cancellationToken);
        return pending
            .Where(r => profiles.ContainsKey(r.UserId))
            .Select(r => new JoinRequestResponse(
                r.Id, r.RequestedAtUtc, r.Note, emails.GetValueOrDefault(r.UserId, string.Empty), ProfileResponse.From(profiles[r.UserId])))
            .ToList();
    }

    /// <summary>Lets the person in (Active from now) or turns the request down. Manager only.</summary>
    public async Task DecideAsync(Guid userId, Guid messId, Guid requestId, bool approve, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        MessAccess.RequireManager(mess, userId);
        var request = await messRepository.FindJoinRequestAsync(messId, requestId, cancellationToken)
            ?? throw new NotFoundException("This request is no longer there. The person may have cancelled it.");

        if (approve)
        {
            mess.Admit(request, userId, NowUtc);
        }
        else
        {
            request.Reject(NowUtc);
        }

        await messRepository.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Allows or stops new join requests (Manager only). Requests already waiting stay.</summary>
    public async Task<MessDetailsResponse> AllowAsync(Guid userId, Guid messId, bool allow, CancellationToken cancellationToken = default)
    {
        var mess = await messRepository.GetRequiredAsync(messId, cancellationToken);
        var manager = MessAccess.RequireManager(mess, userId);
        mess.AllowJoinRequests(allow);
        await messRepository.SaveChangesAsync(cancellationToken);
        return MessDetailsResponse.From(mess, manager);
    }

    private async Task<IReadOnlyList<Guid>> FindUserIdsAsync(string contact, CancellationToken cancellationToken)
    {
        if (contact.Contains('@'))
        {
            return await accounts.FindIdByEmailAsync(contact, cancellationToken) is { } id ? [id] : [];
        }

        // Phones are stored as plain digits; people type them with spaces and dashes.
        var phone = new string(contact.Where(c => c is not (' ' or '-')).ToArray());
        return await profileRepository.FindUserIdsByPhoneAsync(phone, cancellationToken);
    }

    private async Task<MyJoinRequestResponse> ToMineAsync(JoinRequest request, Mess mess, CancellationToken cancellationToken)
    {
        var managerId = mess.Manager!.UserId;
        var names = await profileRepository.GetNamesAsync([managerId], cancellationToken);
        return new MyJoinRequestResponse(request.Id, mess.Name, names[managerId], request.Status, request.RequestedAtUtc);
    }
}
