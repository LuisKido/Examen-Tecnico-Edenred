using FluentValidation;
using Helpdesk.Application.Tickets.Dtos;
using Helpdesk.Domain.Enums;

namespace Helpdesk.Application.Tickets.Validators;

public sealed class CreateTicketDtoValidator : AbstractValidator<CreateTicketDto>
{
    public CreateTicketDtoValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título es requerido.")
            .Length(5, 120).WithMessage("El título debe tener entre 5 y 120 caracteres.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("La descripción es requerida.")
            .Length(10, 2000).WithMessage("La descripción debe tener entre 10 y 2000 caracteres.");

        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("La prioridad no es válida.");
    }
}

public sealed class UpdateTicketDtoValidator : AbstractValidator<UpdateTicketDto>
{
    public UpdateTicketDtoValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título es requerido.")
            .Length(5, 120).WithMessage("El título debe tener entre 5 y 120 caracteres.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("La descripción es requerida.")
            .Length(10, 2000).WithMessage("La descripción debe tener entre 10 y 2000 caracteres.");

        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("La prioridad no es válida.");
    }
}

public sealed class UpdateTicketStatusDtoValidator : AbstractValidator<UpdateTicketStatusDto>
{
    public UpdateTicketStatusDtoValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("El estado no es válido.");
    }
}
