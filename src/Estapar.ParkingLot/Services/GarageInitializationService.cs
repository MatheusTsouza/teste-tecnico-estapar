using Estapar.ParkingLot.Services.Interfaces;

namespace Estapar.ParkingLot.Services;

/// <summary>
/// HostedService que busca a configuração da garagem ao iniciar a aplicação.
/// Requisito funcional: "Ao iniciar a solução, busque e armazene os dados da garagem".
/// 
/// Por que IHostedService e não direto no Program.cs:
/// - Separação de responsabilidade: Program.cs configura DI, não executa lógica
/// - Testável: pode ser unitariamente testado com mock do IGarageService
/// - Resiliência: se falhar, a app continua rodando (pode tentar inicializar depois)
/// 
/// Trade-off:
/// - Se o simulador estiver fora do ar, a app sobe mas sem dados da garagem.
/// - Alternativa: usar BackgroundService com retry em loop, mas seria over-engineering
///   para o teste. O IHostedService falha graciosamente e loga o erro.
/// 
/// Em produção:
/// - Usaria BackgroundService com Polly retry + circuit breaker
/// - Health check endpoint retornaria "Degraded" se garagem não foi inicializada
/// </summary>
public class GarageInitializationService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<GarageInitializationService> _logger;

    public GarageInitializationService(
        IServiceScopeFactory scopeFactory,
        ILogger<GarageInitializationService> logger)
    {
        // IServiceScopeFactory ao invés de injetar IGarageService diretamente.
        // Motivo: IHostedService é Singleton, mas IGarageService (e DbContext) são Scoped.
        // Injetar Scoped em Singleton causa InvalidOperationException em runtime.
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Iniciando serviço de inicialização da garagem...");

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var garageService = scope.ServiceProvider.GetRequiredService<IGarageService>();

            await garageService.InitializeGarageAsync(cancellationToken);

            _logger.LogInformation("Serviço de inicialização da garagem concluído com sucesso.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "Falha ao buscar configuração da garagem no simulador. " +
                "A aplicação continuará rodando, mas sem dados iniciais da garagem. " +
                "Verifique se a URL do simulador está correta em Simulator:BaseUrl.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Erro inesperado ao inicializar a garagem. " +
                "A aplicação continuará rodando, mas sem dados iniciais da garagem.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
