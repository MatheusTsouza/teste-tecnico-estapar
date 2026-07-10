namespace Estapar.ParkingLot.Models.DTOs;

/// <summary>
/// DTO de request para consulta de faturamento.
/// 
/// Observação: O enunciado mostra GET com body JSON, o que é incomum
/// mas tecnicamente válido no HTTP. Para compatibilidade máxima,
/// o controller aceita tanto via query string quanto via body.
/// </summary>
public class RevenueRequest
{
    /// <summary>
    /// Data para consulta no formato "yyyy-MM-dd" (ex: "2025-01-01").
    /// </summary>
    public string Date { get; set; } = string.Empty;

    /// <summary>
    /// Nome do setor (ex: "A").
    /// </summary>
    public string Sector { get; set; } = string.Empty;
}

/// <summary>
/// DTO de response com o faturamento calculado.
/// Formato: { "amount": 0.00, "currency": "BRL", "timestamp": "..." }
/// </summary>
public class RevenueResponse
{
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public DateTime Timestamp { get; set; }
}
