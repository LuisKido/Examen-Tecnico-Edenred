using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets;
using Helpdesk.Application.Tickets.Dtos;
using Helpdesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Persistence.Repositories;

public sealed class TicketRepository : ITicketRepository
{
    private readonly HelpdeskDbContext _db;

    public TicketRepository(HelpdeskDbContext db) => _db = db;

    public async Task<PagedResult<TicketSummaryDto>> SearchAsync(TicketQueryParameters query, CancellationToken ct)
    {
        var q = _db.Tickets.AsNoTracking().AsQueryable();

        // --- Filtros ---
        if (query.Status is not null)
            q = q.Where(t => t.Status == query.Status);

        if (query.Priority is not null)
            q = q.Where(t => t.Priority == query.Priority);

        // --- Búsqueda por texto (case-insensitive) en Title/Description ---
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim().ToLower();
            q = q.Where(t =>
                t.Title.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term));
        }

        // --- Orden ---
        q = ApplySort(q, query.SortBy, query.Desc);

        var total = await q.CountAsync(ct);

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TicketSummaryDto(
                t.Id, t.Title, t.Priority, t.Status,
                t.CreatedAt, t.UpdatedAt, t.CreatedBy,
                t.Comments.Count))
            .ToListAsync(ct);

        return new PagedResult<TicketSummaryDto>(items, query.Page, query.PageSize, total);
    }

    private static IQueryable<Ticket> ApplySort(IQueryable<Ticket> q, string sortBy, bool desc) =>
        (sortBy?.ToLowerInvariant()) switch
        {
            "title"     => desc ? q.OrderByDescending(t => t.Title)     : q.OrderBy(t => t.Title),
            "priority"  => desc ? q.OrderByDescending(t => t.Priority)  : q.OrderBy(t => t.Priority),
            "status"    => desc ? q.OrderByDescending(t => t.Status)    : q.OrderBy(t => t.Status),
            "updatedat" => desc ? q.OrderByDescending(t => t.UpdatedAt) : q.OrderBy(t => t.UpdatedAt),
            _           => desc ? q.OrderByDescending(t => t.CreatedAt) : q.OrderBy(t => t.CreatedAt),
        };

    public async Task<Ticket?> GetByIdAsync(Guid id, bool includeComments, CancellationToken ct)
    {
        var q = _db.Tickets.AsQueryable();
        if (includeComments)
            q = q.Include(t => t.Comments);
        return await q.FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) =>
        _db.Tickets.AnyAsync(t => t.Id == id, ct);

    public async Task AddAsync(Ticket ticket, CancellationToken ct) =>
        await _db.Tickets.AddAsync(ticket, ct);

    public void Update(Ticket ticket) => _db.Tickets.Update(ticket);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
