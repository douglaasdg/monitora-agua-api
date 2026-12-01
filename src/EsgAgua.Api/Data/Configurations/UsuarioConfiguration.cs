using EsgAgua.Api.Data.Seed;
using EsgAgua.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EsgAgua.Api.Data.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nome).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(150);
        builder.Property(u => u.SenhaHash).IsRequired().HasMaxLength(200);

        // Enum salvo como texto ("Admin", "Morador"): fica legível no banco.
        builder.Property(u => u.Perfil).HasConversion<string>().HasMaxLength(20);

        // Login busca por e-mail: índice único evita duplicados e acelera a busca.
        builder.HasIndex(u => u.Email).IsUnique();

        builder.HasData(DadosIniciais.Usuarios);
    }
}
