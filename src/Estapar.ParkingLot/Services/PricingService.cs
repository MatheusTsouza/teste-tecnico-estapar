using Estapar.ParkingLot.Services.Interfaces;

namespace Estapar.ParkingLot.Services;

/// <summary>
/// Serviço de precificação — contém regras de preço dinâmico e cálculo de cobrança.
/// 
/// Decisão de design: Métodos puros (sem acesso a banco).
/// - Prós: 100% testável unitariamente, sem mock de DbContext.
/// - Contras: O caller precisa buscar os dados (occupiedCount, maxCapacity) antes.
/// 
/// Trade-offs do cálculo:
/// - O preço dinâmico é fixado na ENTRADA. Se a lotação muda depois, o preço
///   do veículo já dentro não altera. Isso é consistente com estacionamentos reais.
/// - Arredondamento usa Math.Ceiling: 31 min = 1 hora, 61 min = 2 horas.
///   Nota: o enunciado diz "arredondando para cima", interpretei como ceiling do total de horas.
/// 
/// Gargalos e segurança:
/// - Nenhum gargalo: são operações matemáticas puras in-memory.
/// - Segurança: usar decimal (não double) para valores monetários evita
///   erros de ponto flutuante (ex: 0.1 + 0.2 != 0.3 em double).
/// </summary>
public class PricingService : IPricingService
{
    private const int FreeMinutes = 30;

    public decimal CalculateDynamicPrice(decimal basePrice, int occupiedCount, int maxCapacity)
    {
        if (maxCapacity <= 0)
            throw new ArgumentException("Capacidade máxima deve ser maior que zero.", nameof(maxCapacity));

        var occupancyRate = (double)occupiedCount / maxCapacity;

        // Faixas de preço dinâmico conforme enunciado
        var modifier = occupancyRate switch
        {
            < 0.25 => 0.90m,   // Desconto de 10%
            <= 0.50 => 1.00m,  // Preço normal
            <= 0.75 => 1.10m,  // Acréscimo de 10%
            _ => 1.25m         // Acréscimo de 25%
        };

        return Math.Round(basePrice * modifier, 2);
    }

    public decimal CalculateAmount(DateTime entryTime, DateTime exitTime, decimal dynamicPrice)
    {
        var totalMinutes = (exitTime - entryTime).TotalMinutes;

        // Primeiros 30 minutos são grátis
        if (totalMinutes <= FreeMinutes)
            return 0m;

        // Arredonda para cima: 31 min → 1h, 61 min → 2h, 120 min → 2h
        var totalHours = (int)Math.Ceiling(totalMinutes / 60.0);

        return totalHours * dynamicPrice;
    }

    public bool IsFullCapacity(int occupiedCount, int maxCapacity)
    {
        return occupiedCount >= maxCapacity;
    }
}
