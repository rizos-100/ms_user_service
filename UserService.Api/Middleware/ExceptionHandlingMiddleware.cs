using System.Net;
using System.Text.Json;
using UserService.Domain.Exceptions;

namespace UserService.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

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
        catch (Exception error)
        {
            var (estado, mensaje) = error switch
            {
                UserNotFoundException   => (HttpStatusCode.NotFound, error.Message),
                DuplicateEmailException => (HttpStatusCode.Conflict, error.Message),
                DomainException         => (HttpStatusCode.BadRequest, error.Message),
                _                       => (HttpStatusCode.InternalServerError, "Ocurrió un error inesperado.")
            };

            if (estado == HttpStatusCode.InternalServerError)
                _logger.LogError(error, "Error no controlado en {Path}", context.Request.Path);
            else
                _logger.LogWarning("Error de negocio en {Path}: {Message}", context.Request.Path, error.Message);

            context.Response.StatusCode = (int)estado;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                status = (int)estado,
                error = mensaje,
                traceId = context.TraceIdentifier
            }));
        }
    }
}
