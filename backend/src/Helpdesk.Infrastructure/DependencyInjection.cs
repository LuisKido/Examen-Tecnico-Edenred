using Helpdesk.Application.Abstractions;
using Helpdesk.Infrastructure.Persistence;
using Helpdesk.Infrastructure.Persistence.Repositories;
using Helpdesk.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Infrastructure;

/// <summary>
/// Registro de la capa de infraestructura (EF Core + repositorios + reloj).
/// El proveedor de base de datos se elige por configuración (<c>DatabaseProvider</c>):
/// "Sqlite" (por defecto) o "SqlServer".
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["DatabaseProvider"] ?? "Sqlite";

        services.AddDbContext<HelpdeskDbContext>(options =>
        {
            if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                var cs = configuration.GetConnectionString("SqlServer")
                         ?? @"Server=localhost\SQLEXPRESS;Database=HelpdeskApp;Trusted_Connection=True;TrustServerCertificate=True;";
                options.UseSqlServer(cs);
            }
            else
            {
                var cs = configuration.GetConnectionString("Sqlite")
                         ?? configuration.GetConnectionString("Default")
                         ?? "Data Source=helpdesk.db";
                options.UseSqlite(cs);
            }
        });

        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }
}
