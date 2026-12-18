using Microsoft.AspNetCore.Mvc;

namespace Teste_Pratico.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (Exception exception)
        {
            _logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);

            if (context.Response.HasStarted)
            {
                throw;
            }

            var (statusCode, title, detail) = MapException(exception, context.User.Identity?.IsAuthenticated == true);
            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";

            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            });
        }
    }

    private static (int StatusCode, string Title, string Detail) MapException(
        Exception exception,
        bool isAuthenticated) => exception switch
    {
        ArgumentOutOfRangeException => (StatusCodes.Status400BadRequest, "Valor fora do intervalo", exception.Message),
        ArgumentException => (StatusCodes.Status400BadRequest, "Requisição inválida", exception.Message),
        UnauthorizedAccessException when isAuthenticated =>
            (StatusCodes.Status403Forbidden, "Acesso proibido", "Você não tem permissão para executar esta operação."),
        UnauthorizedAccessException =>
            (StatusCodes.Status401Unauthorized, "Não autenticado",
                string.IsNullOrWhiteSpace(exception.Message)
                    ? "Autentique-se para executar esta operação."
                    : exception.Message),
        KeyNotFoundException => (StatusCodes.Status404NotFound, "Recurso não encontrado", exception.Message),
        InvalidOperationException => (StatusCodes.Status409Conflict, "Conflito de estado", exception.Message),
        _ => (StatusCodes.Status500InternalServerError, "Erro interno", "Ocorreu um erro inesperado.")
    };
}
