using Estapar.ParkingLot.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Estapar.ParkingLot.Data.Configurations;

public class ParkingSessionConfiguration : IEntityTypeConfiguration<ParkingSession>
{
    public void Configure(EntityTypeBuilder<ParkingSession> builder)
    {
        builder.ToTable("ParkingSessions");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.LicensePlate)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(p => p.EntryTime)
            .IsRequired();

        builder.Property(p => p.DynamicPrice)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(p => p.AmountCharged)
            .HasPrecision(10, 2);

        builder.Property(p => p.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Relacionamento: ParkingSession pertence a um Sector
        builder.HasOne(p => p.Sector)
            .WithMany(s => s.ParkingSessions)
            .HasForeignKey(p => p.SectorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relacionamento: ParkingSession pode ter uma Spot (preenchida no PARKED)
        builder.HasOne(p => p.Spot)
            .WithMany()
            .HasForeignKey(p => p.SpotId)
            .OnDelete(DeleteBehavior.SetNull);

        // ─── Índices otimizados ──────────────────────────────────────────────────

        // Buscar sessão ativa por placa: usado nos webhooks PARKED e EXIT
        // SQL: SELECT * FROM ParkingSessions WHERE LicensePlate = @p AND IsActive = 1
        builder.HasIndex(p => new { p.LicensePlate, p.IsActive })
            .HasDatabaseName("IX_ParkingSessions_LicensePlate_IsActive");

        // Calcular receita por setor e data de saída
        // Filtered index: só indexa sessões finalizadas (com ExitTime preenchido)
        // SQL: SELECT SUM(AmountCharged) FROM ParkingSessions WHERE SectorId = @p AND ExitTime >= @d1 AND ExitTime < @d2
        builder.HasIndex(p => new { p.SectorId, p.ExitTime })
            .HasDatabaseName("IX_ParkingSessions_SectorId_ExitTime")
            .HasFilter("[ExitTime] IS NOT NULL");

        // Contar sessões ativas por setor: usado no cálculo de lotação no ENTRY
        // Garante consistência quando veículo entrou (ENTRY) mas ainda não estacionou (PARKED)
        builder.HasIndex(p => new { p.SectorId, p.IsActive })
            .HasDatabaseName("IX_ParkingSessions_SectorId_IsActive");
    }
}
