using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Infrastructure.Persistence;

/// <summary>Datos de ejemplo para poder probar la API/Front al primer arranque.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(HelpdeskDbContext db, CancellationToken ct = default)
    {
        if (await db.Tickets.AnyAsync(ct)) return;

        var ana = new User { Id = Guid.NewGuid(), Email = "ana@corp.com", DisplayName = "Ana Pérez" };
        var luis = new User { Id = Guid.NewGuid(), Email = "luis@corp.com", DisplayName = "Luis Soto" };
        db.Users.AddRange(ana, luis);

        var baseDate = new DateTime(2026, 6, 1, 9, 0, 0, DateTimeKind.Utc);

        var t1 = new Ticket
        {
            Id = Guid.NewGuid(),
            Title = "No puedo acceder al portal de RRHH",
            Description = "Al iniciar sesión el portal devuelve error 500 de forma intermitente desde ayer.",
            Priority = TicketPriority.High,
            Status = TicketStatus.Open,
            CreatedAt = baseDate,
            UpdatedAt = baseDate,
            CreatedBy = ana.Email
        };

        var t2 = new Ticket
        {
            Id = Guid.NewGuid(),
            Title = "Solicitud de nuevo monitor",
            Description = "Necesito un segundo monitor para el puesto de trabajo del nuevo ingreso del equipo.",
            Priority = TicketPriority.Low,
            Status = TicketStatus.InProgress,
            CreatedAt = baseDate.AddDays(1),
            UpdatedAt = baseDate.AddDays(2),
            CreatedBy = luis.Email
        };

        var t3 = new Ticket
        {
            Id = Guid.NewGuid(),
            Title = "Caída del servicio de facturación",
            Description = "El servicio de facturación electrónica no responde y bloquea la emisión de comprobantes.",
            Priority = TicketPriority.Critical,
            Status = TicketStatus.Resolved,
            CreatedAt = baseDate.AddDays(2),
            UpdatedAt = baseDate.AddDays(3),
            CreatedBy = ana.Email
        };

        t1.Comments.Add(new Comment
        {
            Id = Guid.NewGuid(), TicketId = t1.Id, Text = "Reproducido en QA, escalando a infraestructura.",
            CreatedAt = baseDate.AddHours(2), CreatedBy = luis.Email
        });
        t3.Comments.Add(new Comment
        {
            Id = Guid.NewGuid(), TicketId = t3.Id, Text = "Se reinició el pool de aplicaciones, monitoreando.",
            CreatedAt = baseDate.AddDays(2).AddHours(1), CreatedBy = luis.Email
        });

        db.Tickets.AddRange(t1, t2, t3);
        await db.SaveChangesAsync(ct);
    }
}
