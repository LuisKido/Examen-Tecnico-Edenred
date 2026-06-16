namespace Helpdesk.Domain.Entities;

/// <summary>Usuario que crea tickets y comentarios. Identificado por su email.</summary>
public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = default!;
    public string DisplayName { get; set; } = default!;

    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
