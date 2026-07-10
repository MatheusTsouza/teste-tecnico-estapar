namespace Estapar.ParkingLot.Models.DTOs;

/// <summary>
/// DTO raiz da resposta do GET /garage do simulador.
/// Mapeia a estrutura: { "garage": [...], "spots": [...] }
/// </summary>
public class GarageConfigResponse
{
    public List<GarageSectorDto> Garage { get; set; } = new();
    public List<GarageSpotDto> Spots { get; set; } = new();
}

/// <summary>
/// DTO de um setor retornado pelo simulador.
/// Formato: { "sector": "A", "basePrice": 10.0, "max_capacity": 100 }
/// </summary>
public class GarageSectorDto
{
    public string Sector { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public int MaxCapacity { get; set; }
}

/// <summary>
/// DTO de uma vaga retornada pelo simulador.
/// Formato: { "id": 1, "sector": "A", "lat": -23.561684, "lng": -46.655981 }
/// </summary>
public class GarageSpotDto
{
    public int Id { get; set; }
    public string Sector { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
}
