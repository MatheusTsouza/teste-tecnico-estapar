using Estapar.ParkingLot.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Estapar.ParkingLot.Data.Configurations;

public class SpotConfiguration : IEntityTypeConfiguration<Spot>
{
    public void Configure(EntityTypeBuilder<Spot> builder)
    {
        builder.ToTable("Spots");

        // O ID da vaga vem do simulador, não é auto-increment
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .ValueGeneratedNever();

        builder.Property(s => s.Lat)
            .IsRequired();

        builder.Property(s => s.Lng)
            .IsRequired();

        builder.Property(s => s.IsOccupied)
            .IsRequired()
            .HasDefaultValue(false);

        // Relacionamento: Spot pertence a um Sector
        builder.HasOne(s => s.Sector)
            .WithMany(sec => sec.Spots)
            .HasForeignKey(s => s.SectorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Índice composto: consulta frequente para contar vagas ocupadas por setor
        // Usado a cada evento ENTRY para calcular lotação
        // SQL gerado: SELECT COUNT(*) FROM Spots WHERE SectorId = @p AND IsOccupied = 1
        builder.HasIndex(s => new { s.SectorId, s.IsOccupied })
            .HasDatabaseName("IX_Spots_SectorId_IsOccupied");
    }
}
