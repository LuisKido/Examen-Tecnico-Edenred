using Helpdesk.Application.Comments.Dtos;
using Helpdesk.Application.Tickets.Dtos;
using Helpdesk.Domain.Entities;

namespace Helpdesk.Application.Common;

/// <summary>
/// Mapeo manual entidad → DTO. Se prefiere sobre AutoMapper para mantener el
/// mapeo explícito, sin reflexión y fácil de depurar (ver backend-decisions.md).
/// </summary>
public static class MappingExtensions
{
    public static TicketDetailDto ToDetailDto(this Ticket t) => new(
        t.Id, t.Title, t.Description, t.Priority, t.Status,
        t.CreatedAt, t.UpdatedAt, t.CreatedBy,
        t.Comments.OrderBy(c => c.CreatedAt).Select(c => c.ToDto()).ToList());

    public static CommentDto ToDto(this Comment c) =>
        new(c.Id, c.TicketId, c.Text, c.CreatedAt, c.CreatedBy);
}
