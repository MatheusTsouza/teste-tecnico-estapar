using System.Text.Json.Serialization;

namespace Estapar.ParkingLot.Models.DTOs;

/// <summary>
/// DTO unificado para os 3 tipos de evento recebidos via POST /webhook.
/// Campos opcionais permitem usar uma única classe para ENTRY, PARKED e EXIT.
/// 
/// Decisão: DTO único ao invés de 3 DTOs separados (um por evento).
/// - Prós: Simplicidade, o controller recebe um único tipo e delega por EventType.
/// - Contras: Campos nullable que só fazem sentido para determinados eventos.
/// - Em produção: Poderia usar polimorfismo com JsonDerivedType (.NET 7+) ou
///   discriminator pattern, mas para 3 eventos simples é over-engineering.
/// </summary>
public class WebhookEventDto
{
    /// <summary>
    /// Placa do veículo (ex: "ZUL0001"). Presente em todos os eventos.
    /// </summary>
    public string LicensePlate { get; set; } = string.Empty;

    /// <summary>
    /// Tipo do evento: "ENTRY", "PARKED" ou "EXIT".
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// Momento da entrada. Presente apenas no evento ENTRY.
    /// </summary>
    public DateTime? EntryTime { get; set; }

    /// <summary>
    /// Momento da saída. Presente apenas no evento EXIT.
    /// </summary>
    public DateTime? ExitTime { get; set; }

    /// <summary>
    /// Latitude da vaga. Presente apenas no evento PARKED.
    /// </summary>
    public double? Lat { get; set; }

    /// <summary>
    /// Longitude da vaga. Presente apenas no evento PARKED.
    /// </summary>
    public double? Lng { get; set; }
}
