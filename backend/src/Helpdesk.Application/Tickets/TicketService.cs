using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets.Dtos;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Tickets;

/// <summary>
/// Orquesta los casos de uso de tickets: coordina repositorio, reloj y usuario
/// actual, y delega las reglas de negocio (transición de estado) al dominio.
/// </summary>
public sealed class TicketService : ITicketService
{
    private readonly ITicketRepository _repository;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<TicketService> _logger;

    public TicketService(
        ITicketRepository repository,
        IClock clock,
        ICurrentUser currentUser,
        ILogger<TicketService> logger)
    {
        _repository = repository;
        _clock = clock;
        _currentUser = currentUser;
        _logger = logger;
    }

    public Task<PagedResult<TicketSummaryDto>> GetAsync(TicketQueryParameters query, CancellationToken ct) =>
        _repository.SearchAsync(query, ct);

    public async Task<TicketDetailDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var ticket = await _repository.GetByIdAsync(id, includeComments: true, ct)
                     ?? throw new NotFoundException("Ticket", id);
        return ticket.ToDetailDto();
    }

    public async Task<TicketDetailDto> CreateAsync(CreateTicketDto dto, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Priority = dto.Priority,
            Status = TicketStatus.Open,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = _currentUser.UserId
        };

        await _repository.AddAsync(ticket, ct);
        await _repository.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} creado por {User}", ticket.Id, ticket.CreatedBy);
        return ticket.ToDetailDto();
    }

    public async Task<TicketDetailDto> UpdateAsync(Guid id, UpdateTicketDto dto, CancellationToken ct)
    {
        var ticket = await _repository.GetByIdAsync(id, includeComments: true, ct)
                     ?? throw new NotFoundException("Ticket", id);

        ticket.Title = dto.Title.Trim();
        ticket.Description = dto.Description.Trim();
        ticket.Priority = dto.Priority;
        ticket.UpdatedAt = _clock.UtcNow;

        _repository.Update(ticket);
        await _repository.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} actualizado por {User}", ticket.Id, _currentUser.UserId);
        return ticket.ToDetailDto();
    }

    public async Task<TicketDetailDto> ChangeStatusAsync(Guid id, UpdateTicketStatusDto dto, CancellationToken ct)
    {
        var ticket = await _repository.GetByIdAsync(id, includeComments: true, ct)
                     ?? throw new NotFoundException("Ticket", id);

        var previous = ticket.Status;
        ticket.ChangeStatus(dto.Status, _clock.UtcNow); // lanza InvalidStatusTransitionException (409) si no es válida

        _repository.Update(ticket);
        await _repository.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} cambió de {From} a {To} por {User}",
            ticket.Id, previous, ticket.Status, _currentUser.UserId);
        return ticket.ToDetailDto();
    }
}
