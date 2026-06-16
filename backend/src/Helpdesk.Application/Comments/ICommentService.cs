using Helpdesk.Application.Comments.Dtos;

namespace Helpdesk.Application.Comments;

/// <summary>Casos de uso de comentarios.</summary>
public interface ICommentService
{
    Task<IReadOnlyList<CommentDto>> GetByTicketAsync(Guid ticketId, CancellationToken ct);
    Task<CommentDto> AddAsync(Guid ticketId, CreateCommentDto dto, CancellationToken ct);
}
