using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var isInputError = exception is ArgumentException;
        var status = isInputError ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError;
        if (isInputError)
            logger.LogInformation("Rejected request with invalid input. Exception type: {ExceptionType}", exception.GetType().Name);
        else
            logger.LogError("Unhandled API failure. Exception type: {ExceptionType}", exception.GetType().Name);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = isInputError ? "Parâmetro inválido" : "Erro interno",
            Detail = isInputError ? exception.Message : "A solicitação não pôde ser concluída.",
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
