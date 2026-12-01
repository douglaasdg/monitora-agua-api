using EsgAgua.Api.Data.Seed;
using EsgAgua.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsgAgua.Api.Data.Configurations;

public class ImovelConfiguration : IEntityTypeConfiguration<Imovel>
{
    public void Configure(EntityTypeBuilder<Imovel> builder)
    {
        builder.ToTable("Imoveis");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Nome).IsRequired().HasMaxLength(100);
        builder.Property(i => i.Tipo).HasConversion<string>().HasMaxLength(20);

        // Restrict: não deixa apagar usuário ou região que ainda tem imóveis.
        builder.HasOne(i => i.Usuario)
            .WithMany(u => u.Imoveis)
            .HasForeignKey(i => i.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Regiao)
            .WithMany(r => r.Imoveis)
            .HasForeignKey(i => i.RegiaoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(DadosIniciais.Imoveis);
    }
}
