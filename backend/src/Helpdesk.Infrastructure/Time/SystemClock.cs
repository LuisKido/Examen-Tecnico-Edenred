using Helpdesk.Application.Abstractions;

namespace Helpdesk.Infrastructure.Time;

/// <summary>Reloj real del sistema.</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
