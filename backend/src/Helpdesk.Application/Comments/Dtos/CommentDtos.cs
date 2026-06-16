namespace Helpdesk.Application.Comments.Dtos;

/// <summary>Comentario tal como se devuelve al cliente.</summary>
public sealed record CommentDto(
    Guid Id,
    Guid TicketId,
    string Text,
    DateTime CreatedAt,
    string CreatedBy);

/// <summary>Payload de creación de comentario (evita overposting).</summary>
public sealed record CreateCommentDto(string Text);
