namespace Helpdesk.Domain.Enums;

/// <summary>Ciclo de vida de un ticket: Open → InProgress → Resolved → Closed.</summary>
public enum TicketStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2,
    Closed = 3
}
