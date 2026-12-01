using EsgAgua.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EsgAgua.Api.Data;

/// <summary>
/// Ponto de acesso ao banco (EF Core). O mapeamento de cada entidade fica em
/// Data/Configurations, uma classe por entidade, para o DbContext ficar enxuto.
/// </summary>
public class EsgAguaDbContext : DbContext
{
    public EsgAguaDbContext(DbContextOptions<EsgAguaDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Regiao> Regioes => Set<Regiao>();
    public DbSet<Imovel> Imoveis => Set<Imovel>();
    public DbSet<Leitura> Leituras => Set<Leitura>();
    public DbSet<Alerta> Alertas => Set<Alerta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Aplica todas as classes IEntityTypeConfiguration<T> deste projeto.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EsgAguaDbContext).Assembly);
    }
}
