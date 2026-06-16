using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets;

/// <summary>
/// Parámetros de consulta para el listado de tickets:
/// filtrado por estado/prioridad, búsqueda por texto, paginación y orden.
/// </summary>
public sealed class TicketQueryParameters
{
    public TicketStatus? Status { get; set; }
    public TicketPriority? Priority { get; set; }

    /// <summary>Texto buscado en Title/Description (case-insensitive).</summary>
    public string? Q { get; set; }

    private int _page = 1;
    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    private int _pageSize = 10;
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > 100 ? 10 : value;
    }

    /// <summary>Campo de orden: createdAt | updatedAt | priority | status | title.</summary>
    public string SortBy { get; set; } = "createdAt";

    /// <summary>true = descendente (por defecto), false = ascendente.</summary>
    public bool Desc { get; set; } = true;
}
