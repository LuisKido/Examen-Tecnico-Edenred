using FluentAssertions;
using Helpdesk.Application.Common;
using Helpdesk.Application.Tickets;
using Helpdesk.Application.Tickets.Dtos;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Helpdesk.Tests.Application;

public class TicketServiceTests
{
    private static readonly DateTime Now = new(2026, 6, 16, 10, 0, 0, DateTimeKind.Utc);

    private static TicketService BuildService(HelpdeskDbContext db, string user = "tester@corp.com") =>
        new(new TicketRepository(db), new FakeClock(Now), new StubCurrentUser(user),
            NullLogger<TicketService>.Instance);

    [Fact]
    public async Task CreateAsync_SetsDefaults_AndPersists()
    {
        using var db = TestDb.NewContext();
        var service = BuildService(db, "ana@corp.com");

        var dto = new CreateTicketDto("Pantalla azul recurrente", "El equipo muestra pantalla azul al abrir Excel.", TicketPriority.High);
        var created = await service.CreateAsync(dto, default);

        created.Status.Should().Be(TicketStatus.Open);
        created.CreatedBy.Should().Be("ana@corp.com");
        created.CreatedAt.Should().Be(Now);
        (await db.Tickets.FindAsync(created.Id)).Should().NotBeNull();
    }

    [Fact]
    public async Task GetByIdAsync_NotFound_Throws()
    {
        using var db = TestDb.NewContext();
        var service = BuildService(db);

        var act = () => service.GetByIdAsync(Guid.NewGuid(), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task ChangeStatusAsync_InvalidTransition_ThrowsDomainException()
    {
        using var db = TestDb.NewContext();
        var ticket = await SeedTicketAsync(db, TicketStatus.Open);
        var service = BuildService(db);

        var act = () => service.ChangeStatusAsync(ticket.Id, new UpdateTicketStatusDto(TicketStatus.Closed), default);

        await act.Should().ThrowAsync<Helpdesk.Domain.Exceptions.DomainException>();
    }

    [Fact]
    public async Task ChangeStatusAsync_ValidTransition_Updates()
    {
        using var db = TestDb.NewContext();
        var ticket = await SeedTicketAsync(db, TicketStatus.Open);
        var service = BuildService(db);

        var result = await service.ChangeStatusAsync(ticket.Id, new UpdateTicketStatusDto(TicketStatus.InProgress), default);

        result.Status.Should().Be(TicketStatus.InProgress);
        result.UpdatedAt.Should().Be(Now);
    }

    [Fact]
    public async Task GetAsync_FiltersByStatus_AndSearchesText()
    {
        using var db = TestDb.NewContext();
        await SeedTicketAsync(db, TicketStatus.Open, title: "Error en portal de clientes");
        await SeedTicketAsync(db, TicketStatus.Resolved, title: "Solicitud de licencia");
        await SeedTicketAsync(db, TicketStatus.Open, title: "Caída general del sistema");
        var service = BuildService(db);

        var byStatus = await service.GetAsync(new TicketQueryParameters { Status = TicketStatus.Open }, default);
        byStatus.TotalItems.Should().Be(2);

        var byText = await service.GetAsync(new TicketQueryParameters { Q = "portal" }, default);
        byText.TotalItems.Should().Be(1);
        byText.Items[0].Title.Should().Contain("portal");
    }

    [Fact]
    public async Task GetAsync_Paginates()
    {
        using var db = TestDb.NewContext();
        for (var i = 0; i < 15; i++)
            await SeedTicketAsync(db, TicketStatus.Open, title: $"Ticket número {i:D2} de prueba");
        var service = BuildService(db);

        var page2 = await service.GetAsync(new TicketQueryParameters { Page = 2, PageSize = 10 }, default);

        page2.TotalItems.Should().Be(15);
        page2.Items.Should().HaveCount(5);
        page2.TotalPages.Should().Be(2);
    }

    private static async Task<Ticket> SeedTicketAsync(
        HelpdeskDbContext db, TicketStatus status, string title = "Ticket de ejemplo para pruebas")
    {
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = "Descripción de prueba suficientemente larga para pasar validación.",
            Priority = TicketPriority.Medium,
            Status = status,
            CreatedAt = Now.AddMinutes(-Random.Shared.Next(1, 1000)),
            UpdatedAt = Now,
            CreatedBy = "seed@corp.com"
        };
        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
        return ticket;
    }
}
