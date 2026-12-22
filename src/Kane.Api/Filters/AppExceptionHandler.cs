using Kane.Service.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Kane.Api.Filters;

public sealed class AppExceptionHandler(IProblemDetailsService problems, ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not AppException app)
            return false; // inesperada: o handler padrão responde 500 genérico e loga

        var isServerError = app.StatusCode >= 500;
        if (isServerError)
            logger.LogError(exception, "Falha interna ao processar {Path}", context.Request.Path);

        if (app.StatusCode is 401 or 403)
            logger.LogInformation("Acesso negado em {Path}: {Reason}", context.Request.Path, app.Message); // o motivo fica só no log

        var details = new ProblemDetails
        {
            Status = app.StatusCode,
            // 5xx nunca devolve a mensagem: pode citar tipo, atributo ou detalhe interno. Fica só no log.
            Title = isServerError ? "Erro interno." : app.Message,
        };
        if (app is ValidationErrorsException validation)
            details.Extensions["errors"] = validation.Errors;

        context.Response.StatusCode = app.StatusCode;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = details,
            Exception = exception,
        });
    }
}
