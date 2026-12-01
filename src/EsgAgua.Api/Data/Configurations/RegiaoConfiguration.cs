using EsgAgua.Api.Data.Seed;
using EsgAgua.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsgAgua.Api.Data.Configurations;

public class RegiaoConfiguration : IEntityTypeConfiguration<Regiao>
{
    public void Configure(EntityTypeBuilder<Regiao> builder)
    {
        builder.ToTable("Regioes");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Nome).IsRequired().HasMaxLength(100);
        builder.HasIndex(r => r.Nome).IsUnique();

        builder.HasData(DadosIniciais.Regioes);
    }
}
