using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets.Dtos;

namespace Helpdesk.Application.Tickets;

/// <summary>Casos de uso de tickets.</summary>
public interface ITicketService
{
    Task<PagedResult<TicketSummaryDto>> GetAsync(TicketQueryParameters query, CancellationToken ct);
    Task<TicketDetailDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<TicketDetailDto> CreateAsync(CreateTicketDto dto, CancellationToken ct);
    Task<TicketDetailDto> UpdateAsync(Guid id, UpdateTicketDto dto, CancellationToken ct);
    Task<TicketDetailDto> ChangeStatusAsync(Guid id, UpdateTicketStatusDto dto, CancellationToken ct);
}
