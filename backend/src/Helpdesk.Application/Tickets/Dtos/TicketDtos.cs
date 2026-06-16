using Helpdesk.Application.Comments.Dtos;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets.Dtos;

/// <summary>Resumen de ticket para el listado (incluye conteo de comentarios).</summary>
public sealed record TicketSummaryDto(
    Guid Id,
    string Title,
    TicketPriority Priority,
    TicketStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string CreatedBy,
    int CommentCount);

/// <summary>Detalle completo de un ticket, con sus comentarios.</summary>
public sealed record TicketDetailDto(
    Guid Id,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string CreatedBy,
    IReadOnlyList<CommentDto> Comments);

/// <summary>Payload de creación. No expone Id/Status/fechas (evita overposting).</summary>
public sealed record CreateTicketDto(
    string Title,
    string Description,
    TicketPriority Priority);

/// <summary>Payload de actualización de campos principales.</summary>
public sealed record UpdateTicketDto(
    string Title,
    string Description,
    TicketPriority Priority);

/// <summary>Payload de cambio de estado.</summary>
public sealed record UpdateTicketStatusDto(TicketStatus Status);
