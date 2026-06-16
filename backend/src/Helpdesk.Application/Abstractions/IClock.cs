namespace Helpdesk.Application.Abstractions;

/// <summary>Abstracción del reloj para hacer testeable la lógica dependiente del tiempo.</summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
