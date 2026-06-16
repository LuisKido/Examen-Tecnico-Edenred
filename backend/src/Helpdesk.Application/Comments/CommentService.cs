using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Comments.Dtos;
using Helpdesk.Application.Common;
using Helpdesk.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Comments;

/// <summary>Casos de uso de comentarios sobre un ticket.</summary>
public sealed class CommentService : ICommentService
{
    private readonly ICommentRepository _comments;
    private readonly ITicketRepository _tickets;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CommentService> _logger;

    public CommentService(
        ICommentRepository comments,
        ITicketRepository tickets,
        IClock clock,
        ICurrentUser currentUser,
        ILogger<CommentService> logger)
    {
        _comments = comments;
        _tickets = tickets;
        _clock = clock;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CommentDto>> GetByTicketAsync(Guid ticketId, CancellationToken ct)
    {
        if (!await _tickets.ExistsAsync(ticketId, ct))
            throw new NotFoundException("Ticket", ticketId);

        var comments = await _comments.GetByTicketAsync(ticketId, ct);
        return comments.Select(c => c.ToDto()).ToList();
    }

    public async Task<CommentDto> AddAsync(Guid ticketId, CreateCommentDto dto, CancellationToken ct)
    {
        if (!await _tickets.ExistsAsync(ticketId, ct))
            throw new NotFoundException("Ticket", ticketId);

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            TicketId = ticketId,
            Text = dto.Text.Trim(),
            CreatedAt = _clock.UtcNow,
            CreatedBy = _currentUser.UserId
        };

        await _comments.AddAsync(comment, ct);
        await _comments.SaveChangesAsync(ct);

        _logger.LogInformation("Comentario {CommentId} agregado al ticket {TicketId} por {User}",
            comment.Id, ticketId, comment.CreatedBy);
        return comment.ToDto();
    }
}
