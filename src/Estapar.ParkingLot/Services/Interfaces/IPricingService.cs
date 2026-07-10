namespace Estapar.ParkingLot.Services.Interfaces;

/// <summary>
/// Contrato para o serviço de precificação.
/// Separado do ParkingService para respeitar o Single Responsibility Principle.
/// Facilita testes unitários: regras de preço testáveis sem dependência de banco.
/// </summary>
public interface IPricingService
{
    /// <summary>
    /// Calcula o preço dinâmico por hora baseado na lotação atual do setor.
    /// Chamado no momento da ENTRADA do veículo.
    /// 
    /// Regras:
    /// - Lotação &lt; 25%:  basePrice × 0.90 (desconto 10%)
    /// - Lotação ≤ 50%:  basePrice × 1.00 (normal)
    /// - Lotação ≤ 75%:  basePrice × 1.10 (acréscimo 10%)
    /// - Lotação ≤ 100%: basePrice × 1.25 (acréscimo 25%)
    /// </summary>
    /// <param name="basePrice">Preço base do setor.</param>
    /// <param name="occupiedCount">Quantidade de vagas/sessões ocupadas no setor.</param>
    /// <param name="maxCapacity">Capacidade máxima do setor.</param>
    /// <returns>Preço dinâmico por hora.</returns>
    decimal CalculateDynamicPrice(decimal basePrice, int occupiedCount, int maxCapacity);

    /// <summary>
    /// Calcula o valor a ser cobrado na saída do veículo.
    /// 
    /// Regras:
    /// - Primeiros 30 min: grátis (R$ 0,00)
    /// - Após 30 min: ceil(horas_totais) × preçoDinâmico
    /// </summary>
    /// <param name="entryTime">Momento da entrada.</param>
    /// <param name="exitTime">Momento da saída.</param>
    /// <param name="dynamicPrice">Preço dinâmico calculado na entrada.</param>
    /// <returns>Valor total a ser cobrado.</returns>
    decimal CalculateAmount(DateTime entryTime, DateTime exitTime, decimal dynamicPrice);

    /// <summary>
    /// Verifica se o estacionamento está lotado (lotação = 100%).
    /// </summary>
    bool IsFullCapacity(int occupiedCount, int maxCapacity);
}
