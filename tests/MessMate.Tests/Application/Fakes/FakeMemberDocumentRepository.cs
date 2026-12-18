using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Tests.Application.Fakes;

/// <summary>In-memory stand-in for the document repository.</summary>
internal sealed class FakeMemberDocumentRepository : IMemberDocumentRepository
{
    private readonly List<MemberDocument> _documents = [];

    public Task<IReadOnlyList<MemberDocument>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<MemberDocument>>(_documents.Where(d => d.UserId == userId).OrderBy(d => d.Kind).ToList());

    public Task<MemberDocument?> FindAsync(Guid userId, DocumentKind kind, CancellationToken cancellationToken = default) =>
        Task.FromResult(_documents.SingleOrDefault(d => d.UserId == userId && d.Kind == kind));

    public void Add(MemberDocument document) => _documents.Add(document);

    public void Remove(MemberDocument document) => _documents.Remove(document);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
