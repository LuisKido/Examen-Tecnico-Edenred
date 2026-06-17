using Helpdesk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Helpdesk.Tests.Integration;

/// <summary>
/// Arranca la API real en memoria, reemplazando el proveedor SQLite por
/// EF InMemory para aislar las pruebas de integración. Se ejercita todo el
/// pipeline HTTP: filtros de validación, middleware de errores, controllers y EF.
/// </summary>
public sealed class HelpdeskApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Quita el registro real del DbContext (SQLite) ...
            var toRemove = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<HelpdeskDbContext>)
                         || d.ServiceType == typeof(DbContextOptions)
                         || d.ServiceType == typeof(HelpdeskDbContext))
                .ToList();
            foreach (var descriptor in toRemove)
                services.Remove(descriptor);

            // ... y lo reemplaza por InMemory (el arranque usa EnsureCreated + seed).
            services.AddDbContext<HelpdeskDbContext>(options =>
                options.UseInMemoryDatabase("helpdesk-integration-tests"));
        });
    }
}
