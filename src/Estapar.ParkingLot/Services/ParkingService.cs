using Estapar.ParkingLot.Data;
using Estapar.ParkingLot.Models.DTOs;
using Estapar.ParkingLot.Models.Entities;
using Estapar.ParkingLot.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Estapar.ParkingLot.Services;

/// <summary>
/// Serviço de estacionamento — orquestra a lógica de negócio dos webhooks.
/// 
/// Fluxo: Controller (thin) → ParkingService (lógica) → DbContext (dados)
///                                ↓
///                          PricingService (cálculos puros)
/// 
/// Decisões de design:
/// - A lotação é contada por sessões ativas (IsActive), não por spots ocupados (IsOccupied).
///   Motivo: entre ENTRY e PARKED, o veículo está DENTRO da garagem mas não estacionou ainda.
///   Se contássemos apenas spots, a lotação estaria errada nesse intervalo.
/// 
/// - A busca de vaga no PARKED usa distância euclidiana (Pythagorean).
///   Suficiente para o teste técnico onde as coordenadas estão na mesma região.
///   Em produção: usaria Haversine formula ou Spatial Index do SQL Server.
/// 
/// Gargalos de performance:
/// - Cada ENTRY faz COUNT de sessões ativas por setor → mitigado por índice IX_ParkingSessions_SectorId_IsActive
/// - Concorrência: dois veículos entrando ao mesmo tempo podem ter race condition na lotação.
///   Em produção: usaria transação SERIALIZABLE ou distributed lock (Redis).
///   No teste: risco aceitável, eventos vêm do simulador sequencialmente.
/// </summary>
public class ParkingService : IParkingService
{
    private readonly AppDbContext _context;
    private readonly IPricingService _pricingService;
    private readonly ILogger<ParkingService> _logger;

    public ParkingService(
        AppDbContext context,
        IPricingService pricingService,
        ILogger<ParkingService> logger)
    {
        _context = context;
        _pricingService = pricingService;
        _logger = logger;
    }

    /// <summary>
    /// Processa evento ENTRY: veículo passa pela cancela de entrada.
    /// 1. Encontra o setor com vagas disponíveis
    /// 2. Verifica se a lotação permite entrada
    /// 3. Calcula o preço dinâmico
    /// 4. Cria a sessão de estacionamento
    /// </summary>
    public async Task HandleEntryAsync(WebhookEventDto eventDto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(eventDto.LicensePlate))
            throw new ArgumentException("Placa do veículo é obrigatória.");

        if (eventDto.EntryTime is null)
            throw new ArgumentException("Horário de entrada é obrigatório para evento ENTRY.");

        // Verificar se já existe sessão ativa para esta placa (evita duplicatas)
        var existingSession = await _context.ParkingSessions
            .AnyAsync(p => p.LicensePlate == eventDto.LicensePlate && p.IsActive, cancellationToken);

        if (existingSession)
        {
            _logger.LogWarning("Veículo {Plate} já possui sessão ativa. Ignorando ENTRY duplicado.", eventDto.LicensePlate);
            return;
        }

        // Buscar o primeiro setor com capacidade disponível
        // Nota: garagem tem um único grupo de cancelas, setores são divisões lógicas
        var sectors = await _context.Sectors.ToListAsync(cancellationToken);

        Sector? targetSector = null;
        int occupiedCount = 0;

        foreach (var sector in sectors)
        {
            occupiedCount = await _context.ParkingSessions
                .CountAsync(p => p.SectorId == sector.Id && p.IsActive, cancellationToken);

            if (!_pricingService.IsFullCapacity(occupiedCount, sector.MaxCapacity))
            {
                targetSector = sector;
                break;
            }
        }

        if (targetSector is null)
        {
            _logger.LogWarning("Estacionamento lotado. Entrada bloqueada para veículo {Plate}.", eventDto.LicensePlate);
            throw new InvalidOperationException($"Estacionamento lotado. Não é possível aceitar o veículo {eventDto.LicensePlate}.");
        }

        // Calcular preço dinâmico baseado na lotação atual
        var dynamicPrice = _pricingService.CalculateDynamicPrice(
            targetSector.BasePrice, occupiedCount, targetSector.MaxCapacity);

        // Criar sessão de estacionamento
        var session = new ParkingSession
        {
            LicensePlate = eventDto.LicensePlate,
            EntryTime = eventDto.EntryTime.Value,
            SectorId = targetSector.Id,
            DynamicPrice = dynamicPrice,
            IsActive = true
        };

        _context.ParkingSessions.Add(session);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "ENTRY: Veículo {Plate} entrou no setor {Sector}. Lotação: {Occupied}/{Max}. Preço dinâmico: R${Price:F2}/h.",
            eventDto.LicensePlate, targetSector.Name, occupiedCount + 1, targetSector.MaxCapacity, dynamicPrice);
    }

    /// <summary>
    /// Processa evento PARKED: veículo estacionou em uma vaga específica.
    /// 1. Busca a sessão ativa pela placa
    /// 2. Encontra a vaga mais próxima das coordenadas (lat/lng)
    /// 3. Associa a vaga à sessão e marca como ocupada
    /// </summary>
    public async Task HandleParkedAsync(WebhookEventDto eventDto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(eventDto.LicensePlate))
            throw new ArgumentException("Placa do veículo é obrigatória.");

        if (eventDto.Lat is null || eventDto.Lng is null)
            throw new ArgumentException("Coordenadas (lat/lng) são obrigatórias para evento PARKED.");

        // Buscar sessão ativa do veículo
        var session = await _context.ParkingSessions
            .FirstOrDefaultAsync(p => p.LicensePlate == eventDto.LicensePlate && p.IsActive, cancellationToken);

        if (session is null)
        {
            _logger.LogWarning("Nenhuma sessão ativa encontrada para veículo {Plate} no evento PARKED.", eventDto.LicensePlate);
            return;
        }

        // Encontrar a vaga mais próxima das coordenadas informadas
        // Usa distância euclidiana — suficiente para escala de um estacionamento
        var spot = await _context.Spots
            .Where(s => s.SectorId == session.SectorId && !s.IsOccupied)
            .OrderBy(s =>
                Math.Pow(s.Lat - eventDto.Lat.Value, 2) +
                Math.Pow(s.Lng - eventDto.Lng.Value, 2))
            .FirstOrDefaultAsync(cancellationToken);

        if (spot is null)
        {
            _logger.LogWarning(
                "Nenhuma vaga disponível encontrada no setor {SectorId} para veículo {Plate}.",
                session.SectorId, eventDto.LicensePlate);
            return;
        }

        // Associar vaga à sessão e marcar como ocupada
        session.SpotId = spot.Id;
        spot.IsOccupied = true;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "PARKED: Veículo {Plate} estacionou na vaga {SpotId} (lat: {Lat}, lng: {Lng}).",
            eventDto.LicensePlate, spot.Id, spot.Lat, spot.Lng);
    }

    /// <summary>
    /// Processa evento EXIT: veículo saindo do estacionamento.
    /// 1. Busca a sessão ativa pela placa
    /// 2. Calcula o valor baseado no tempo (30 min grátis + tarifa/hora)
    /// 3. Libera a vaga e encerra a sessão
    /// </summary>
    public async Task HandleExitAsync(WebhookEventDto eventDto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(eventDto.LicensePlate))
            throw new ArgumentException("Placa do veículo é obrigatória.");

        if (eventDto.ExitTime is null)
            throw new ArgumentException("Horário de saída é obrigatório para evento EXIT.");

        // Buscar sessão ativa do veículo
        var session = await _context.ParkingSessions
            .Include(p => p.Spot)
            .FirstOrDefaultAsync(p => p.LicensePlate == eventDto.LicensePlate && p.IsActive, cancellationToken);

        if (session is null)
        {
            _logger.LogWarning("Nenhuma sessão ativa encontrada para veículo {Plate} no evento EXIT.", eventDto.LicensePlate);
            return;
        }

        // Calcular valor a ser cobrado
        var amount = _pricingService.CalculateAmount(session.EntryTime, eventDto.ExitTime.Value, session.DynamicPrice);

        // Encerrar sessão
        session.ExitTime = eventDto.ExitTime.Value;
        session.AmountCharged = amount;
        session.IsActive = false;

        // Liberar vaga (se foi associada no PARKED)
        if (session.Spot is not null)
        {
            session.Spot.IsOccupied = false;
        }

        await _context.SaveChangesAsync(cancellationToken);

        var duration = eventDto.ExitTime.Value - session.EntryTime;
        _logger.LogInformation(
            "EXIT: Veículo {Plate} saiu. Tempo: {Duration:hh\\:mm}. Valor cobrado: R${Amount:F2}.",
            eventDto.LicensePlate, duration, amount);
    }

    /// <summary>
    /// Calcula a receita total de um setor em uma data específica.
    /// Utiliza o índice IX_ParkingSessions_SectorId_ExitTime para eficiência.
    /// </summary>
    public async Task<RevenueResponse> CalculateRevenueAsync(RevenueRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Sector))
            throw new ArgumentException("O setor é obrigatório para consulta de receita.");

        if (!DateTime.TryParse(request.Date, out var date))
            throw new ArgumentException("Formato de data inválido. Use AAAA-MM-DD.");

        var sector = await _context.Sectors
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Name == request.Sector, cancellationToken);

        if (sector is null)
            throw new KeyNotFoundException($"Setor '{request.Sector}' não encontrado.");

        var nextDay = date.AddDays(1);

        var amount = await _context.ParkingSessions
            .AsNoTracking()
            .Where(p => p.SectorId == sector.Id && p.ExitTime >= date && p.ExitTime < nextDay)
            .SumAsync(p => p.AmountCharged ?? 0m, cancellationToken);

        return new RevenueResponse
        {
            Amount = amount,
            Currency = "BRL",
            Timestamp = DateTime.UtcNow // Use UTC time explicitly
        };
    }
}
