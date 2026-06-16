using Helpdesk.Api.Common;
using Helpdesk.Application.Comments;
using Helpdesk.Application.Comments.Dtos;
using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets;
using Helpdesk.Application.Tickets.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

/// <summary>Gestión de tickets de soporte.</summary>
[ApiController]
[Route("api/tickets")]
[Produces("application/json")]
public sealed class TicketsController : ControllerBase
{
    private readonly ITicketService _tickets;
    private readonly ICommentService _comments;

    public TicketsController(ITicketService tickets, ICommentService comments)
    {
        _tickets = tickets;
        _comments = comments;
    }

    /// <summary>Lista tickets con filtros, búsqueda por texto, orden y paginación.</summary>
    /// <response code="200">Página de tickets.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TicketSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TicketSummaryDto>>> Get(
        [FromQuery] TicketQueryParameters query, CancellationToken ct)
        => Ok(await _tickets.GetAsync(query, ct));

    /// <summary>Obtiene el detalle de un ticket, incluyendo sus comentarios.</summary>
    /// <response code="200">Ticket encontrado.</response>
    /// <response code="404">No existe un ticket con ese Id.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailDto>> GetById(Guid id, CancellationToken ct)
        => Ok(await _tickets.GetByIdAsync(id, ct));

    /// <summary>Crea un ticket. El estado inicial siempre es <c>Open</c>.</summary>
    /// <response code="201">Ticket creado.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDetailDto>> Create([FromBody] CreateTicketDto dto, CancellationToken ct)
    {
        var created = await _tickets.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Actualiza los campos principales de un ticket (no el estado).</summary>
    /// <response code="200">Ticket actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe un ticket con ese Id.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailDto>> Update(Guid id, [FromBody] UpdateTicketDto dto, CancellationToken ct)
        => Ok(await _tickets.UpdateAsync(id, dto, ct));

    /// <summary>Cambia el estado de un ticket respetando la máquina de estados.</summary>
    /// <response code="200">Estado actualizado.</response>
    /// <response code="400">Estado inválido.</response>
    /// <response code="404">No existe un ticket con ese Id.</response>
    /// <response code="409">Transición de estado no permitida.</response>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailDto>> ChangeStatus(Guid id, [FromBody] UpdateTicketStatusDto dto, CancellationToken ct)
        => Ok(await _tickets.ChangeStatusAsync(id, dto, ct));

    /// <summary>Lista los comentarios de un ticket.</summary>
    /// <response code="200">Comentarios del ticket.</response>
    /// <response code="404">No existe un ticket con ese Id.</response>
    [HttpGet("{id:guid}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<CommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CommentDto>>> GetComments(Guid id, CancellationToken ct)
        => Ok(await _comments.GetByTicketAsync(id, ct));

    /// <summary>Agrega un comentario a un ticket.</summary>
    /// <response code="201">Comentario creado.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe un ticket con ese Id.</response>
    [HttpPost("{id:guid}/comments")]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiError), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentDto>> AddComment(Guid id, [FromBody] CreateCommentDto dto, CancellationToken ct)
    {
        var created = await _comments.AddAsync(id, dto, ct);
        return CreatedAtAction(nameof(GetComments), new { id }, created);
    }
}
