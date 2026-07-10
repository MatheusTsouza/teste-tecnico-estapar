namespace Estapar.ParkingLot.Models.Entities;

/// <summary>
/// Representa uma vaga individual do estacionamento.
/// Cada vaga pertence a um setor e possui coordenadas geográficas para
/// associação com veículos via evento PARKED (lat/lng).
/// </summary>
public class Spot
{
    /// <summary>
    /// ID da vaga — vem diretamente da API do simulador (não é auto-increment).
    /// </summary>
    public int Id { get; set; }

    public int SectorId { get; set; }

    /// <summary>
    /// Latitude da vaga. Usada para associar veículo à vaga no evento PARKED.
    /// </summary>
    public double Lat { get; set; }

    /// <summary>
    /// Longitude da vaga. Usada para associar veículo à vaga no evento PARKED.
    /// </summary>
    public double Lng { get; set; }

    /// <summary>
    /// Indica se a vaga está atualmente ocupada.
    /// Marcada como true no PARKED, liberada (false) no EXIT.
    /// </summary>
    public bool IsOccupied { get; set; }

    // Navegação
    public Sector Sector { get; set; } = null!;
}
