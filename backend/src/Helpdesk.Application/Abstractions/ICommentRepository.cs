using Helpdesk.Domain.Entities;

namespace Helpdesk.Application.Abstractions;

/// <summary>Acceso a persistencia de comentarios. Implementado en Infrastructure.</summary>
public interface ICommentRepository
{
    Task<IReadOnlyList<Comment>> GetByTicketAsync(Guid ticketId, CancellationToken ct);

    Task AddAsync(Comment comment, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
