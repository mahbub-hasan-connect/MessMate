using MessMate.Application.Common.Interfaces;
using MessMate.Domain.Entities;
using MessMate.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MessMate.Infrastructure.Persistence.Repositories;

/// <summary>EF Core-backed implementation of <see cref="IMemberDocumentRepository"/>.</summary>
/// <param name="dbContext">The database context.</param>
internal sealed class MemberDocumentRepository(AppDbContext dbContext) : IMemberDocumentRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<MemberDocument>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.MemberDocuments.Where(d => d.UserId == userId).OrderBy(d => d.Kind).ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<MemberDocument?> FindAsync(Guid userId, DocumentKind kind, CancellationToken cancellationToken = default) =>
        dbContext.MemberDocuments.SingleOrDefaultAsync(d => d.UserId == userId && d.Kind == kind, cancellationToken);

    /// <inheritdoc />
    public void Add(MemberDocument document) => dbContext.MemberDocuments.Add(document);

    /// <inheritdoc />
    public void Remove(MemberDocument document) => dbContext.MemberDocuments.Remove(document);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => dbContext.SaveChangesAsync(cancellationToken);
}
