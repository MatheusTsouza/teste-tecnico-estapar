using Estapar.ParkingLot.Models.DTOs;

namespace Estapar.ParkingLot.Services.Interfaces;

/// <summary>
/// Contrato para o serviço de estacionamento.
/// Orquestra a lógica de negócio para os eventos ENTRY, PARKED e EXIT.
/// </summary>
public interface IParkingService
{
    Task HandleEntryAsync(WebhookEventDto eventDto, CancellationToken cancellationToken = default);
    Task HandleParkedAsync(WebhookEventDto eventDto, CancellationToken cancellationToken = default);
    Task HandleExitAsync(WebhookEventDto eventDto, CancellationToken cancellationToken = default);
    Task<RevenueResponse> CalculateRevenueAsync(RevenueRequest request, CancellationToken cancellationToken = default);
}
