using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Persistence.Repositories;

public sealed class CommentRepository : ICommentRepository
{
    private readonly HelpdeskDbContext _db;

    public CommentRepository(HelpdeskDbContext db) => _db = db;

    public async Task<IReadOnlyList<Comment>> GetByTicketAsync(Guid ticketId, CancellationToken ct) =>
        await _db.Comments.AsNoTracking()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(ct);

    public async Task AddAsync(Comment comment, CancellationToken ct) =>
        await _db.Comments.AddAsync(comment, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
