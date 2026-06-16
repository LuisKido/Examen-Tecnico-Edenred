using System.Text.Json;
using Helpdesk.Api.Common;
using Helpdesk.Application.Common;
using Helpdesk.Domain.Exceptions;

namespace Helpdesk.Api.Middleware;

/// <summary>
/// Manejo de errores global. Traduce las excepciones a respuestas HTTP
/// consistentes:
///   ValidationException            → 400
///   NotFoundException              → 404
///   DomainException (negocio/estado) → 409
///   cualquier otra                 → 500
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (FluentValidation.ValidationException ex)
        {
            var errors = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

            await WriteAsync(context, StatusCodes.Status400BadRequest,
                "Error de validación.", errors: errors);
        }
        catch (NotFoundException ex)
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, "Recurso no encontrado.", detail: ex.Message);
        }
        catch (DomainException ex)
        {
            // Conflictos de negocio (ej. transición de estado inválida).
            await WriteAsync(context, StatusCodes.Status409Conflict, "Conflicto con el estado actual del recurso.", detail: ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error no controlado procesando {Method} {Path}",
                context.Request.Method, context.Request.Path);

            await WriteAsync(context, StatusCodes.Status500InternalServerError,
                "Ocurrió un error inesperado.");
        }
    }

    private static async Task WriteAsync(
        HttpContext context, int status, string title,
        string? detail = null, IDictionary<string, string[]>? errors = null)
    {
        if (context.Response.HasStarted) return;

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";

        var payload = new ApiError
        {
            Status = status,
            Title = title,
            Detail = detail,
            Errors = errors,
            TraceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
