using MessMate.Domain.Entities;
using MessMate.Domain.Enums;

namespace MessMate.Application.Common.Interfaces;

/// <summary>Persistence for <see cref="MemberDocument"/>.</summary>
public interface IMemberDocumentRepository
{
    /// <summary>Every document of a user, in kind order.</summary>
    Task<IReadOnlyList<MemberDocument>> ListAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The user's document of one kind, if uploaded.</summary>
    Task<MemberDocument?> FindAsync(Guid userId, DocumentKind kind, CancellationToken cancellationToken = default);

    /// <summary>Marks a new document to be inserted on the next save.</summary>
    void Add(MemberDocument document);

    /// <summary>Marks a document to be deleted on the next save.</summary>
    void Remove(MemberDocument document);

    /// <summary>Persists all pending changes.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
