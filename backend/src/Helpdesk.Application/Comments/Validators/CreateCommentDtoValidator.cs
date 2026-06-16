using FluentValidation;
using Helpdesk.Application.Comments.Dtos;

namespace Helpdesk.Application.Comments.Validators;

public sealed class CreateCommentDtoValidator : AbstractValidator<CreateCommentDto>
{
    public CreateCommentDtoValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("El comentario es requerido.")
            .Length(2, 1000).WithMessage("El comentario debe tener entre 2 y 1000 caracteres.");
    }
}
