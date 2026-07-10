namespace Estapar.ParkingLot.Models.Entities;

/// <summary>
/// Representa um setor lógico da garagem.
/// Setores são divisões lógicas (não físicas) para organização do pool de vagas.
/// Cada setor possui um preço base e capacidade máxima independentes.
/// </summary>
public class Sector
{
    public int Id { get; set; }

    /// <summary>
    /// Identificador do setor (ex: "A", "B"). Vem da API do simulador.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Preço base por hora do setor (em BRL).
    /// Usado como referência para o cálculo de preço dinâmico.
    /// </summary>
    public decimal BasePrice { get; set; }

    /// <summary>
    /// Capacidade máxima de vagas deste setor.
    /// </summary>
    public int MaxCapacity { get; set; }

    // Navegação
    public ICollection<Spot> Spots { get; set; } = new List<Spot>();
    public ICollection<ParkingSession> ParkingSessions { get; set; } = new List<ParkingSession>();
}
