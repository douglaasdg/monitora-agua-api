using EsgAgua.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsgAgua.Api.Data.Configurations;

public class LeituraConfiguration : IEntityTypeConfiguration<Leitura>
{
    public void Configure(EntityTypeBuilder<Leitura> builder)
    {
        builder.ToTable("Leituras");
        builder.HasKey(l => l.Id);

        builder.HasOne(l => l.Imovel)
            .WithMany(i => i.Leituras)
            .HasForeignKey(l => l.ImovelId)
            .OnDelete(DeleteBehavior.Cascade);

        // Consultas otimizadas: a listagem paginada filtra por imóvel e ordena por data,
        // e as regras de alerta buscam as últimas leituras do imóvel. Este índice cobre os dois casos.
        // Único: o mesmo sensor não pode mandar duas leituras do mesmo imóvel no mesmo instante
        // (reenvio duplicado). A violação vira 409 no ExcecaoGlobalHandler.
        builder.HasIndex(l => new { l.ImovelId, l.DataHora }).IsUnique();
    }
}
