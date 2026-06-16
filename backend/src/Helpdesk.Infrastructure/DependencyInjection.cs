using Helpdesk.Application.Abstractions;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Persistence.Repositories;
using Helpdesk.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Infrastructure;

/// <summary>Registro de la capa de infraestructura (EF Core + SQLite, repos, reloj).</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? "Data Source=helpdesk.db";

        services.AddDbContext<HelpdeskDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }
}
