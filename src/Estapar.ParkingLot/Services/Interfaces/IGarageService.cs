using Estapar.ParkingLot.Models.DTOs;

namespace Estapar.ParkingLot.Services.Interfaces;

/// <summary>
/// Contrato para o serviço de gerenciamento da garagem.
/// Responsável por buscar a configuração do simulador e persistir no banco.
/// </summary>
public interface IGarageService
{
    /// <summary>
    /// Busca a configuração da garagem no simulador (GET /garage)
    /// e persiste setores e vagas no banco de dados.
    /// Operação idempotente: pode ser chamada múltiplas vezes sem duplicar dados.
    /// </summary>
    Task InitializeGarageAsync(CancellationToken cancellationToken = default);
}
