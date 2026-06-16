using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Helpdesk.Api.Filters;

/// <summary>
/// Filtro de acción que ejecuta el <see cref="IValidator{T}"/> de FluentValidation
/// correspondiente sobre cada argumento del action antes de invocarlo.
/// Si falla, lanza <see cref="ValidationException"/> que el middleware traduce a 400.
/// </summary>
public sealed class ValidationFilter : IAsyncActionFilter
{
    private readonly IServiceProvider _services;

    public ValidationFilter(IServiceProvider services) => _services = services;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (_services.GetService(validatorType) is IValidator validator)
            {
                var validationContext = new ValidationContext<object>(argument);
                var result = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);
                if (!result.IsValid)
                    throw new ValidationException(result.Errors);
            }
        }

        await next();
    }
}
