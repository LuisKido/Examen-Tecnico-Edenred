namespace Helpdesk.Api.Common;

/// <summary>
/// Forma consistente de respuesta de error para toda la API.
/// </summary>
public sealed class ApiError
{
    public int Status { get; init; }
    public string Title { get; init; } = default!;

    /// <summary>Detalle opcional (mensaje de la excepción de negocio).</summary>
    public string? Detail { get; init; }

    /// <summary>Errores de validación por campo (solo en 400).</summary>
    public IDictionary<string, string[]>? Errors { get; init; }

    /// <summary>Identificador de la traza para correlacionar con los logs.</summary>
    public string? TraceId { get; init; }
}
