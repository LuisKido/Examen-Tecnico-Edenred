namespace Helpdesk.Application.Common;

/// <summary>
/// Recurso no encontrado. La capa API la traduce a un 404 Not Found.
/// </summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string resource, object key)
        : base($"No se encontró {resource} con identificador '{key}'.") { }
}
