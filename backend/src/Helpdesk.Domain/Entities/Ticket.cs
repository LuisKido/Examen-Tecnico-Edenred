using Helpdesk.Domain.Enums;
using Helpdesk.Domain.Exceptions;

namespace Helpdesk.Domain.Entities;

/// <summary>
/// Ticket de soporte (helpdesk). Encapsula las reglas de negocio que no deben
/// vivir en los servicios de aplicación: validación de invariantes y la máquina
/// de estados de su ciclo de vida.
/// </summary>
public class Ticket
{
    public Guid Id { get; set; }
    public string Title { get; set; } = default!;
    public string Description { get; set; } = default!;
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string CreatedBy { get; set; } = default!;

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();

    /// <summary>
    /// Transiciones de estado permitidas. Define la máquina de estados del ticket;
    /// cualquier transición fuera de este mapa es un conflicto de negocio (409).
    /// Se permite el "reopen" hacia atrás para reflejar operativa real de soporte.
    /// </summary>
    private static readonly IReadOnlyDictionary<TicketStatus, TicketStatus[]> AllowedTransitions =
        new Dictionary<TicketStatus, TicketStatus[]>
        {
            [TicketStatus.Open]       = new[] { TicketStatus.InProgress },
            [TicketStatus.InProgress] = new[] { TicketStatus.Resolved, TicketStatus.Open },
            [TicketStatus.Resolved]   = new[] { TicketStatus.Closed, TicketStatus.InProgress },
            [TicketStatus.Closed]     = new[] { TicketStatus.Open }, // reabrir
        };

    public static bool CanTransition(TicketStatus from, TicketStatus to) =>
        from == to || (AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to));

    /// <summary>
    /// Cambia el estado validando la máquina de estados.
    /// </summary>
    /// <exception cref="InvalidStatusTransitionException">Si la transición no está permitida.</exception>
    public void ChangeStatus(TicketStatus newStatus, DateTime utcNow)
    {
        if (Status == newStatus) return;

        if (!CanTransition(Status, newStatus))
            throw new InvalidStatusTransitionException(Status.ToString(), newStatus.ToString());

        Status = newStatus;
        UpdatedAt = utcNow;
    }
}
