using Estapar.ParkingLot.Models.DTOs;
using Estapar.ParkingLot.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Estapar.ParkingLot.Controllers;

/// <summary>
/// Controller para receber eventos do simulador via webhook.
/// 
/// Padrão: Controller FINO — apenas recebe o request, valida o tipo de evento,
/// delega para o Service Layer e retorna o response.
/// Zero lógica de negócio aqui.
/// 
/// Retorna HTTP 200 em caso de sucesso (requisito do simulador).
/// Exceções são tratadas pelo ExceptionHandlingMiddleware global.
/// </summary>
[ApiController]
[Route("[controller]")]
public class WebhookController : ControllerBase
{
    private readonly IParkingService _parkingService;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(IParkingService parkingService, ILogger<WebhookController> logger)
    {
        _parkingService = parkingService;
        _logger = logger;
    }

    /// <summary>
    /// Recebe eventos de veículos: ENTRY, PARKED e EXIT.
    /// </summary>
    /// <param name="eventDto">Payload do evento do simulador.</param>
    /// <param name="cancellationToken">Cancellation Token para controle de cancelamentos.</param>
    /// <returns>HTTP 200 em caso de sucesso.</returns>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReceiveEvent([FromBody] WebhookEventDto eventDto, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Webhook recebido: {EventType} para placa {Plate}.", eventDto.EventType, eventDto.LicensePlate);

        switch (eventDto.EventType?.ToUpperInvariant())
        {
            case "ENTRY":
                await _parkingService.HandleEntryAsync(eventDto, cancellationToken);
                break;

            case "PARKED":
                await _parkingService.HandleParkedAsync(eventDto, cancellationToken);
                break;

            case "EXIT":
                await _parkingService.HandleExitAsync(eventDto, cancellationToken);
                break;

            default:
                _logger.LogWarning("Tipo de evento desconhecido: {EventType}.", eventDto.EventType);
                return BadRequest(new { error = $"Tipo de evento desconhecido: {eventDto.EventType}" });
        }

        return Ok();
    }
}
