using Estapar.ParkingLot.Data.Configurations;
using Estapar.ParkingLot.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Estapar.ParkingLot.Data;

/// <summary>
/// DbContext principal da aplicação.
/// 
/// Decisão: Usar Fluent API (via IEntityTypeConfiguration) ao invés de Data Annotations.
/// - Prós: Entidades limpas (POCO), configuração centralizada, mais flexível.
/// - Contras: Mais verboso que Data Annotations.
/// - Em produção: Mesma abordagem, é o padrão recomendado pela Microsoft.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Sector> Sectors => Set<Sector>();
    public DbSet<Spot> Spots => Set<Spot>();
    public DbSet<ParkingSession> ParkingSessions => Set<ParkingSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new SectorConfiguration());
        modelBuilder.ApplyConfiguration(new SpotConfiguration());
        modelBuilder.ApplyConfiguration(new ParkingSessionConfiguration());
    }
}
