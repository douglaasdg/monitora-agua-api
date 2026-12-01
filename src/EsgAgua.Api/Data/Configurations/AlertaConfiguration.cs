using EsgAgua.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsgAgua.Api.Data.Configurations;

public class AlertaConfiguration : IEntityTypeConfiguration<Alerta>
{
    public void Configure(EntityTypeBuilder<Alerta> builder)
    {
        builder.ToTable("Alertas");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Severidade).HasConversion<string>().HasMaxLength(10);
        builder.Property(a => a.Mensagem).IsRequired().HasMaxLength(500);

        builder.HasOne(a => a.Imovel)
            .WithMany(i => i.Alertas)
            .HasForeignKey(a => a.ImovelId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict aqui porque o SQL Server não aceita dois caminhos de cascata
        // até a mesma tabela (Imovel → Alerta e Imovel → Leitura → Alerta).
        builder.HasOne(a => a.Leitura)
            .WithMany()
            .HasForeignKey(a => a.LeituraId)
            .OnDelete(DeleteBehavior.Restrict);

        // Consultas otimizadas: a listagem paginada filtra por Resolvido e ordena por data.
        builder.HasIndex(a => new { a.Resolvido, a.DataHora });
        builder.HasIndex(a => a.ImovelId);
    }
}
