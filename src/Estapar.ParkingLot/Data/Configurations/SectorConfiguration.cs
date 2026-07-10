using Estapar.ParkingLot.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Estapar.ParkingLot.Data.Configurations;

public class SectorConfiguration : IEntityTypeConfiguration<Sector>
{
    public void Configure(EntityTypeBuilder<Sector> builder)
    {
        builder.ToTable("Sectors");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(s => s.BasePrice)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(s => s.MaxCapacity)
            .IsRequired();

        // Índice único no nome do setor — não pode existir dois setores "A"
        builder.HasIndex(s => s.Name)
            .IsUnique();
    }
}
