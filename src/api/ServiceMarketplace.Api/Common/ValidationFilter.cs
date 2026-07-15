using FluentValidation;

namespace ServiceMarketplace.Api.Common;

/// <summary>
/// Reusable Minimal-API endpoint filter that runs the registered FluentValidation validator for a
/// request body and short-circuits with an RFC-7807 validation problem on failure. Established here
/// (the first chunk with request bodies) so every later domain wires validation the same way.
/// </summary>
public sealed class ValidationFilter<T>(IValidator<T> validator) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var model = context.Arguments.OfType<T>().FirstOrDefault();
        if (model is null)
            return TypedResults.Problem("Request body was missing or malformed.", statusCode: 400);

        var result = await validator.ValidateAsync(model, context.HttpContext.RequestAborted);
        if (!result.IsValid)
            return TypedResults.ValidationProblem(result.ToDictionary());

        return await next(context);
    }
}

public static class ValidationFilterExtensions
{
    /// <summary>Attach FluentValidation for request type <typeparamref name="T"/> to an endpoint.</summary>
    public static RouteHandlerBuilder WithValidation<T>(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter<ValidationFilter<T>>();
}
