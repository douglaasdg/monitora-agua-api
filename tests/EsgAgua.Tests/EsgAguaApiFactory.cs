using System.Net.Http.Headers;
using EsgAgua.Api.Data;
using EsgAgua.Api.Models;
using EsgAgua.Api.Services.Autenticacao;
using EsgAgua.Api.Services.Clima;
using EsgAgua.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace EsgAgua.Tests;

/// <summary>
/// Sobe a API inteira em memória para os testes de integração, sem depender de nada externo:
/// - Banco: SQLite em memória no lugar do SQL Server. A conexão fica aberta enquanto a fábrica existir
///   (banco em memória some quando a última conexão fecha) e o schema + seed é criado com EnsureCreated.
///   Cada classe de teste (IClassFixture) ganha uma fábrica e, portanto, um banco próprio.
/// - Open-Meteo: trocada pelo ClimaServiceFake (sem internet).
/// - JWT: chave própria dos testes; CriarCliente gera um token de verdade pelo TokenService da API.
/// - Ambiente "Testing": o Program.cs não roda Migrate (as migrations são do SQL Server).
/// </summary>
public class EsgAguaApiFactory : WebApplicationFactory<Program>
{
    public const string ChaveJwtDeTeste = "chave-jwt-usada-somente-nos-testes-0123456789";

    private readonly SqliteConnection _conexao = new("DataSource=:memory:");

    public EsgAguaApiFactory()
    {
        _conexao.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Chave"] = ChaveJwtDeTeste,
                // Todos os testes saem do mesmo "IP": sem isso o rate limit do login atrapalharia.
                ["Seguranca:LoginTentativasPorMinuto"] = "1000"
            }));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<EsgAguaDbContext>>();
            services.AddDbContext<EsgAguaDbContext>(options => options.UseSqlite(_conexao));

            services.RemoveAll<IClimaService>();
            services.AddSingleton<IClimaService, ClimaServiceFake>();
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Cria as tabelas e grava o seed (usuários, regiões, imóveis) do HasData.
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<EsgAguaDbContext>().Database.EnsureCreated();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _conexao.Dispose();
        }
    }

    /// <summary>HttpClient já com "Authorization: Bearer {token}" do perfil pedido.</summary>
    public HttpClient CriarCliente(PerfilUsuario perfil, int usuarioId = 1) =>
        Autenticar(CreateClient(), Services, perfil, usuarioId);

    /// <summary>Versão para fábricas derivadas (WithWebHostBuilder), que têm o próprio Services.</summary>
    public static HttpClient Autenticar(HttpClient client, IServiceProvider services, PerfilUsuario perfil, int usuarioId = 1)
    {
        using var scope = services.CreateScope();
        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var (token, _) = tokenService.GerarToken(new Usuario
        {
            Id = usuarioId,
            Nome = $"Usuário de teste {perfil}",
            Email = $"teste.{perfil.ToString().ToLowerInvariant()}@esgagua.com",
            Perfil = perfil
        });

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
