namespace Estapar.ParkingLot.Models.Entities;

/// <summary>
/// Representa uma sessão de estacionamento de um veículo.
/// Ciclo de vida: ENTRY → PARKED → EXIT
/// 
/// Decisões de design:
/// - DynamicPrice é fixado na ENTRADA baseado na lotação naquele momento.
///   Isso é justo: se o estacionamento enche depois, o preço do veículo já dentro não muda.
/// - AmountCharged é calculado apenas na SAÍDA com base no tempo de permanência.
/// - IsActive serve como flag para consultas rápidas (evita joins complexos).
/// </summary>
public class ParkingSession
{
    public int Id { get; set; }

    /// <summary>
    /// Placa do veículo (ex: "ZUL0001").
    /// </summary>
    public string LicensePlate { get; set; } = string.Empty;

    /// <summary>
    /// Momento da entrada do veículo na garagem.
    /// </summary>
    public DateTime EntryTime { get; set; }

    /// <summary>
    /// Momento da saída do veículo. Null enquanto o veículo está dentro.
    /// </summary>
    public DateTime? ExitTime { get; set; }

    /// <summary>
    /// Vaga associada ao veículo (preenchida no evento PARKED).
    /// Pode ser null entre ENTRY e PARKED.
    /// </summary>
    public int? SpotId { get; set; }

    /// <summary>
    /// Setor onde o veículo está estacionado.
    /// </summary>
    public int SectorId { get; set; }

    /// <summary>
    /// Preço por hora calculado dinamicamente no momento da ENTRADA,
    /// baseado na lotação atual do setor.
    /// </summary>
    public decimal DynamicPrice { get; set; }

    /// <summary>
    /// Valor total cobrado na saída. Null enquanto o veículo está dentro.
    /// Calculado: ceil(horas) × DynamicPrice (primeiros 30 min grátis).
    /// </summary>
    public decimal? AmountCharged { get; set; }

    /// <summary>
    /// Flag para indicar se a sessão está ativa (veículo dentro do estacionamento).
    /// Facilita queries de busca sem precisar verificar ExitTime IS NULL.
    /// </summary>
    public bool IsActive { get; set; }

    // Navegação
    public Spot? Spot { get; set; }
    public Sector Sector { get; set; } = null!;
}
