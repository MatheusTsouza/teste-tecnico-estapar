using Estapar.ParkingLot.Data;
using Estapar.ParkingLot.Middleware;
using Estapar.ParkingLot.Services;
using Estapar.ParkingLot.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ─── Entity Framework Core + SQL Server ──────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null);
        }));

// ─── Swagger / OpenAPI ───────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Estapar Parking Lot API",
        Version = "v1",
        Description = "API para gerenciamento de estacionamento — controle de vagas, entrada/saída de veículos e cálculo de receita."
    });

    // Configurando Swagger para ler os comentários XML (adiciona descrições ricas na UI)
    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
});

// ─── Controllers ─────────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower;
    });

// ─── HttpClient para buscar configuração da garagem ──────────────────────────
builder.Services.AddHttpClient("GarageSimulator", client =>
{
    var baseUrl = builder.Configuration["Simulator:BaseUrl"]
        ?? throw new InvalidOperationException("Simulator:BaseUrl não configurado em appsettings.json");

    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// ─── Services (Service Layer) ────────────────────────────────────────────────
builder.Services.AddScoped<IGarageService, GarageService>();
builder.Services.AddScoped<IPricingService, PricingService>();
builder.Services.AddScoped<IParkingService, ParkingService>();

// ─── HostedService: Inicialização da garagem ao startup ──────────────────────
builder.Services.AddHostedService<GarageInitializationService>();

var app = builder.Build();

// ─── Middleware de tratamento global de exceções ─────────────────────────────
app.UseMiddleware<ExceptionHandlingMiddleware>();

// ─── Swagger (disponível em todos os ambientes para o teste) ─────────────────
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Estapar Parking Lot API v1");
    options.RoutePrefix = "swagger";
});

app.MapControllers();

app.Run();
