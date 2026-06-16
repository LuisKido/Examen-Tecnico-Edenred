namespace Helpdesk.Domain.Entities;

/// <summary>Comentario asociado a un ticket.</summary>
public class Comment
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public string Text { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = default!;

    public Ticket Ticket { get; set; } = default!;
}
