using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Hush.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            var errors = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ValidationProblemDetails(errors)
            {
                Title = "Please review your submission",
                Status = StatusCodes.Status400BadRequest,
                Detail = "One or more fields did not meet the validation requirements."
            });
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            // Never log request body or letter content
            logger.LogError(
                "Unhandled exception on {Method} {Path}. ErrorType={ErrorType}",
                context.Request.Method,
                context.Request.Path,
                ex.GetType().Name);

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Title = "Something went wrong",
                Status = StatusCodes.Status500InternalServerError,
                Detail = "We couldn't complete that request right now. No private words were logged."
            });
        }
    }
}
