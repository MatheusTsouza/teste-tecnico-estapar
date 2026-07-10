using Estapar.ParkingLot.Models.DTOs;
using Estapar.ParkingLot.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Estapar.ParkingLot.Controllers;

/// <summary>
/// Controller para consulta de faturamento.
/// </summary>
[ApiController]
[Route("[controller]")]
public class RevenueController : ControllerBase
{
    private readonly IParkingService _parkingService;
    private readonly ILogger<RevenueController> _logger;

    public RevenueController(IParkingService parkingService, ILogger<RevenueController> logger)
    {
        _parkingService = parkingService;
        _logger = logger;
    }

    /// <summary>
    /// Consulta o faturamento total de um setor em uma data específica.
    /// Aceita os parâmetros via QueryString ou Body JSON para flexibilidade com o simulador.
    /// </summary>
    /// <param name="date">Data no formato yyyy-MM-dd</param>
    /// <param name="sector">Nome do setor (ex: "A")</param>
    /// <param name="bodyRequest">Opcional: Payload JSON (caso o simulador envie via Body)</param>
    /// <param name="cancellationToken">Cancellation Token para controle de cancelamentos.</param>
    /// <returns>Objeto contendo amount, currency e timestamp</returns>
    [HttpGet]
    [ProducesResponseType(typeof(RevenueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRevenue(
        [FromQuery] string? date, 
        [FromQuery] string? sector, 
        [FromBody] RevenueRequest? bodyRequest, 
        CancellationToken cancellationToken)
    {
        // Prioriza BodyRequest se existir, senão usa Query Params
        var request = bodyRequest ?? new RevenueRequest { Date = date ?? "", Sector = sector ?? "" };

        if (string.IsNullOrWhiteSpace(request.Date) || string.IsNullOrWhiteSpace(request.Sector))
        {
            return BadRequest(new { error = "Os parâmetros 'date' e 'sector' são obrigatórios (via query ou body)." });
        }

        _logger.LogInformation("Consulta de receita solicitada: Setor {Sector}, Data {Date}", request.Sector, request.Date);

        var response = await _parkingService.CalculateRevenueAsync(request, cancellationToken);
        return Ok(response);
    }
}
