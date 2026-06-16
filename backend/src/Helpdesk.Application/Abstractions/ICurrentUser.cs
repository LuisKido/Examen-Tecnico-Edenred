namespace Helpdesk.Application.Abstractions;

/// <summary>
/// Identidad del usuario que ejecuta la operación. En esta prueba se resuelve
/// desde el header <c>X-User</c> (stub de autenticación, ver ADR de auth).
/// </summary>
public interface ICurrentUser
{
    /// <summary>Email/identificador del usuario actual; "anonymous" si no se envió.</summary>
    string UserId { get; }
}
