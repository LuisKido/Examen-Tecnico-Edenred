using Helpdesk.Application.Abstractions;

namespace Helpdesk.Api.Security;

/// <summary>
/// Resuelve el usuario actual desde el header <c>X-User</c>.
/// Es un stub de autenticación: en producción se reemplazaría por la identidad
/// del token JWT sin tocar la capa de aplicación (ver ADR de auth).
/// </summary>
public sealed class CurrentUser : ICurrentUser
{
    public const string HeaderName = "X-User";

    public CurrentUser(IHttpContextAccessor accessor)
    {
        var header = accessor.HttpContext?.Request.Headers[HeaderName].ToString();
        UserId = string.IsNullOrWhiteSpace(header) ? "anonymous" : header.Trim();
    }

    public string UserId { get; }
}
