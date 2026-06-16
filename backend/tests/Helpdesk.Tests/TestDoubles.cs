using Helpdesk.Application.Abstractions;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Tests;

/// <summary>Reloj fijo para pruebas deterministas.</summary>
public sealed class FakeClock : IClock
{
    public FakeClock(DateTime utcNow) => UtcNow = utcNow;
    public DateTime UtcNow { get; }
}

/// <summary>Usuario actual fijo.</summary>
public sealed class StubCurrentUser : ICurrentUser
{
    public StubCurrentUser(string userId) => UserId = userId;
    public string UserId { get; }
}

/// <summary>Crea un <see cref="HelpdeskDbContext"/> sobre el provider InMemory.</summary>
public static class TestDb
{
    public static HelpdeskDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<HelpdeskDbContext>()
            .UseInMemoryDatabase($"helpdesk-tests-{Guid.NewGuid()}")
            .Options;
        return new HelpdeskDbContext(options);
    }
}
