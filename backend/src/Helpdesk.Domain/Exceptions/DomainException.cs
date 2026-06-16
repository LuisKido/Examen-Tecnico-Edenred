namespace Helpdesk.Domain.Exceptions;

/// <summary>
/// Excepción base para violaciones de reglas de negocio del dominio.
/// La capa API la traduce a un 409 Conflict.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

/// <summary>Se lanza cuando se intenta una transición de estado no permitida.</summary>
public sealed class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException(string from, string to)
        : base($"Transición de estado inválida: '{from}' → '{to}'.") { }
}
