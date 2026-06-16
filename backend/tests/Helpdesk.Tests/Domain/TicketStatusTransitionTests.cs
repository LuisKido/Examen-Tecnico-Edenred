using FluentAssertions;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Domain.Exceptions;
using Xunit;

namespace Helpdesk.Tests.Domain;

/// <summary>Pruebas de la máquina de estados del ticket (regla de negocio del dominio).</summary>
public class TicketStatusTransitionTests
{
    private static readonly DateTime Now = new(2026, 6, 16, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.InProgress)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Resolved)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Open)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Closed)]
    [InlineData(TicketStatus.Resolved, TicketStatus.InProgress)]
    [InlineData(TicketStatus.Closed, TicketStatus.Open)]
    public void ChangeStatus_AllowedTransition_UpdatesStatus(TicketStatus from, TicketStatus to)
    {
        var ticket = new Ticket { Status = from, UpdatedAt = DateTime.MinValue };

        ticket.ChangeStatus(to, Now);

        ticket.Status.Should().Be(to);
        ticket.UpdatedAt.Should().Be(Now);
    }

    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.Resolved)]
    [InlineData(TicketStatus.Open, TicketStatus.Closed)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Closed)]
    [InlineData(TicketStatus.Closed, TicketStatus.Resolved)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Open)]
    public void ChangeStatus_InvalidTransition_Throws(TicketStatus from, TicketStatus to)
    {
        var ticket = new Ticket { Status = from };

        var act = () => ticket.ChangeStatus(to, Now);

        act.Should().Throw<InvalidStatusTransitionException>();
    }

    [Fact]
    public void ChangeStatus_SameStatus_IsNoOp()
    {
        var ticket = new Ticket { Status = TicketStatus.Open, UpdatedAt = DateTime.MinValue };

        ticket.ChangeStatus(TicketStatus.Open, Now);

        ticket.Status.Should().Be(TicketStatus.Open);
        ticket.UpdatedAt.Should().Be(DateTime.MinValue); // no se tocó
    }
}
