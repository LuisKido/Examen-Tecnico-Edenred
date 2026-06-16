using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets;
using Helpdesk.Application.Tickets.Dtos;
using Helpdesk.Domain.Entities;

namespace Helpdesk.Application.Abstractions;

/// <summary>Acceso a persistencia de tickets. Implementado en Infrastructure.</summary>
public interface ITicketRepository
{
    /// <summary>Listado filtrado/buscado/paginado, proyectado a resumen con conteo de comentarios.</summary>
    Task<PagedResult<TicketSummaryDto>> SearchAsync(TicketQueryParameters query, CancellationToken ct);

    /// <summary>Obtiene un ticket por Id. <paramref name="includeComments"/> carga la colección.</summary>
    Task<Ticket?> GetByIdAsync(Guid id, bool includeComments, CancellationToken ct);

    Task<bool> ExistsAsync(Guid id, CancellationToken ct);

    Task AddAsync(Ticket ticket, CancellationToken ct);

    void Update(Ticket ticket);

    /// <summary>Confirma los cambios pendientes en la unidad de trabajo.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}
