using System.Text.Json;
using Estapar.ParkingLot.Data;
using Estapar.ParkingLot.Models.DTOs;
using Estapar.ParkingLot.Models.Entities;
using Estapar.ParkingLot.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Estapar.ParkingLot.Services;

/// <summary>
/// Serviço responsável por buscar configuração da garagem no simulador
/// e persistir setores e vagas no banco de dados.
/// 
/// Decisões de design:
/// - Upsert (insert or update) para garantir idempotência.
///   Se a aplicação reiniciar, não duplica dados.
/// - Usa IHttpClientFactory ao invés de new HttpClient() para evitar
///   socket exhaustion (problema clássico em .NET).
/// 
/// Trade-offs:
/// - Alternativa: Poderia usar EF Core ExecuteUpdateAsync (bulk) ao invés de
///   loop individual, mas para o volume esperado (dezenas de vagas), não há ganho.
/// - Em produção com milhares de vagas: usaria SqlBulkCopy ou MERGE statement.
/// </summary>
public class GarageService : IGarageService
{
    private readonly AppDbContext _context;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GarageService> _logger;

    public GarageService(
        AppDbContext context,
        IHttpClientFactory httpClientFactory,
        ILogger<GarageService> logger)
    {
        _context = context;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task InitializeGarageAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando busca de configuração da garagem no simulador...");

        var garageConfig = await FetchGarageConfigAsync(cancellationToken);

        if (garageConfig is null || garageConfig.Garage.Count == 0)
        {
            _logger.LogWarning("Configuração da garagem retornou vazia. Nenhum dado persistido.");
            return;
        }

        await PersistSectorsAsync(garageConfig.Garage, cancellationToken);
        await PersistSpotsAsync(garageConfig.Spots, cancellationToken);

        _logger.LogInformation(
            "Garagem inicializada com sucesso: {SectorCount} setor(es), {SpotCount} vaga(s).",
            garageConfig.Garage.Count,
            garageConfig.Spots.Count);
    }

    /// <summary>
    /// Busca a configuração da garagem via GET /garage no simulador.
    /// O HttpClient já está configurado com BaseUrl e timeout via IHttpClientFactory.
    /// </summary>
    private async Task<GarageConfigResponse?> FetchGarageConfigAsync(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("GarageSimulator");

        var response = await client.GetAsync("/garage", cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true
        };

        return JsonSerializer.Deserialize<GarageConfigResponse>(json, options);
    }

    /// <summary>
    /// Persiste os setores no banco usando upsert (insert ou update).
    /// Se o setor já existe (por nome), atualiza preço e capacidade.
    /// </summary>
    private async Task PersistSectorsAsync(List<GarageSectorDto> sectors, CancellationToken cancellationToken)
    {
        foreach (var sectorDto in sectors)
        {
            var existingSector = await _context.Sectors
                .FirstOrDefaultAsync(s => s.Name == sectorDto.Sector, cancellationToken);

            if (existingSector is not null)
            {
                existingSector.BasePrice = sectorDto.BasePrice;
                existingSector.MaxCapacity = sectorDto.MaxCapacity;
                _logger.LogDebug("Setor '{Sector}' atualizado.", sectorDto.Sector);
            }
            else
            {
                _context.Sectors.Add(new Sector
                {
                    Name = sectorDto.Sector,
                    BasePrice = sectorDto.BasePrice,
                    MaxCapacity = sectorDto.MaxCapacity
                });
                _logger.LogDebug("Setor '{Sector}' criado.", sectorDto.Sector);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Persiste as vagas no banco usando upsert.
    /// Associa cada vaga ao setor correspondente pelo nome.
    /// O ID da vaga vem do simulador (ValueGeneratedNever).
    /// </summary>
    private async Task PersistSpotsAsync(List<GarageSpotDto> spots, CancellationToken cancellationToken)
    {
        // Carrega o mapeamento nome→id dos setores para associar as vagas
        var sectorMap = await _context.Sectors
            .ToDictionaryAsync(s => s.Name, s => s.Id, cancellationToken);

        foreach (var spotDto in spots)
        {
            if (!sectorMap.TryGetValue(spotDto.Sector, out var sectorId))
            {
                _logger.LogWarning("Vaga {SpotId} referencia setor '{Sector}' inexistente. Ignorando.", spotDto.Id, spotDto.Sector);
                continue;
            }

            var existingSpot = await _context.Spots
                .FindAsync(new object[] { spotDto.Id }, cancellationToken);

            if (existingSpot is not null)
            {
                existingSpot.SectorId = sectorId;
                existingSpot.Lat = spotDto.Lat;
                existingSpot.Lng = spotDto.Lng;
            }
            else
            {
                _context.Spots.Add(new Spot
                {
                    Id = spotDto.Id,
                    SectorId = sectorId,
                    Lat = spotDto.Lat,
                    Lng = spotDto.Lng,
                    IsOccupied = false
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
