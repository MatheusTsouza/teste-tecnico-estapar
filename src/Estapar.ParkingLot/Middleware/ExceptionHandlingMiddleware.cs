using System.Net;
using System.Text.Json;

namespace Estapar.ParkingLot.Middleware;

/// <summary>
/// Middleware global para tratamento de exceções não capturadas.
/// Centraliza o tratamento de erros evitando try-catch espalhado nos controllers.
/// 
/// Trade-off:
/// - Prós: Resposta consistente para qualquer erro, log centralizado, controllers limpos.
/// - Contras: Exceções específicas de domínio precisam ser mapeadas aqui (pode crescer).
/// - Em produção: Usaria ProblemDetails (RFC 7807) e integraria com Application Insights.
/// </summary>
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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exceção não tratada: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, message) = exception switch
        {
            ArgumentException => (HttpStatusCode.BadRequest, exception.Message),
            KeyNotFoundException => (HttpStatusCode.NotFound, exception.Message),
            InvalidOperationException => (HttpStatusCode.Conflict, exception.Message),
            _ => (HttpStatusCode.InternalServerError, "Erro interno do servidor.")
        };

        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            error = message,
            status = (int)statusCode,
            timestamp = DateTime.UtcNow
        };

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        });

        await context.Response.WriteAsync(json);
    }
}
