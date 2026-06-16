using FluentValidation;
using Helpdesk.Application.Comments;
using Helpdesk.Application.Tickets;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Application;

/// <summary>Registro de los servicios de la capa de aplicación.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ICommentService, CommentService>();

        // Registra todos los AbstractValidator<> de este ensamblado.
        services.AddValidatorsFromAssemblyContaining<TicketService>();

        return services;
    }
}
