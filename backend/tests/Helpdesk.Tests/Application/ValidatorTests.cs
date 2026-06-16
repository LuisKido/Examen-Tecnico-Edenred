using FluentAssertions;
using FluentValidation.TestHelper;
using Helpdesk.Application.Comments.Dtos;
using Helpdesk.Application.Comments.Validators;
using Helpdesk.Application.Tickets.Dtos;
using Helpdesk.Application.Tickets.Validators;
using Helpdesk.Domain.Enums;
using Xunit;

namespace Helpdesk.Tests.Application;

public class ValidatorTests
{
    private readonly CreateTicketDtoValidator _ticketValidator = new();
    private readonly CreateCommentDtoValidator _commentValidator = new();

    [Theory]
    [InlineData("abc", "Descripción válida de prueba.")]          // título < 5
    [InlineData("", "Descripción válida de prueba.")]             // título vacío
    [InlineData("Título válido", "corto")]                        // descripción < 10
    public void CreateTicket_Invalid_FailsValidation(string title, string description)
    {
        var result = _ticketValidator.TestValidate(new CreateTicketDto(title, description, TicketPriority.Low));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void CreateTicket_Valid_Passes()
    {
        var dto = new CreateTicketDto("Problema de red", "No hay conexión a internet en el piso 2 desde la mañana.", TicketPriority.High);
        _ticketValidator.TestValidate(dto).IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")] // < 2
    public void CreateComment_Invalid_FailsValidation(string text)
    {
        _commentValidator.TestValidate(new CreateCommentDto(text)).IsValid.Should().BeFalse();
    }
}
