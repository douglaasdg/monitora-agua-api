using System.Net;
using System.Net.Http.Json;
using EsgAgua.Api.Models;
using EsgAgua.Api.ViewModels.Comum;
using EsgAgua.Api.ViewModels.Leituras;

namespace EsgAgua.Tests.Controllers;

public class LeiturasControllerTests : IClassFixture<EsgAguaApiFactory>
{
    private readonly EsgAguaApiFactory _factory;
    private readonly HttpClient _client;

    // Base fixa no passado recente (o validador recusa datas futuras e com mais de 1 ano).
    private static readonly DateTime OntemUtc = DateTime.UtcNow.Date.AddDays(-1);

    public LeiturasControllerTests(EsgAguaApiFactory factory)
    {
        _factory = factory;
        _client = factory.CriarCliente(PerfilUsuario.Admin);
    }

    [Fact]
    public async Task Get_ReturnsHttpStatusCode200()
    {
        // Arrange
        var request = "/api/leituras?page=1&pageSize=10";

        // Act
        var response = await _client.GetAsync(request);

        // Assert
        response.EnsureSuccessStatusCode(); // Esta linha verifica se o status code é 200
    }

    [Fact]
    public async Task Post_RegistraLeitura_Retorna201()
    {
        var response = await _client.PostAsJsonAsync("/api/leituras", new
        {
            imovelId = 2,
            dataHora = OntemUtc.AddHours(15),
            volumeLitros = 12.5,
            vazaoLitrosMin = 3.0
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Post_TresLeiturasDeMadrugadaComVazao_GeraAlertaDeVazamento()
    {
        // 04:00, 04:30 e 05:00 UTC = 01:00, 01:30 e 02:00 em Brasília (madrugada).
        RegistroLeituraResultadoViewModel? ultima = null;
        foreach (var minutos in new[] { 240, 270, 300 })
        {
            var response = await _client.PostAsJsonAsync("/api/leituras", new
            {
                imovelId = 1,
                dataHora = OntemUtc.AddMinutes(minutos),
                volumeLitros = 2,
                vazaoLitrosMin = 1.5
            });
            response.EnsureSuccessStatusCode();
            ultima = await response.Content.ReadFromJsonAsync<RegistroLeituraResultadoViewModel>();
        }

        var alerta = Assert.Single(ultima!.AlertasGerados);
        Assert.Equal("Vazamento", alerta.Tipo);
        Assert.Equal("Media", alerta.Severidade);
    }

    [Fact]
    public async Task Morador_NaoRegistraNemEnxergaLeiturasDeImovelDeOutroUsuario()
    {
        // Imóvel 3 é da empresa (usuário 3); o morador é o usuário 2.
        await _client.PostAsJsonAsync("/api/leituras", new
        {
            imovelId = 3,
            dataHora = OntemUtc.AddHours(20),
            volumeLitros = 50,
            vazaoLitrosMin = 5
        });

        var morador = _factory.CriarCliente(PerfilUsuario.Morador, usuarioId: 2);

        var post = await morador.PostAsJsonAsync("/api/leituras", new { imovelId = 3, volumeLitros = 1, vazaoLitrosMin = 0 });
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);

        var pagina = await morador.GetFromJsonAsync<PaginaViewModel<LeituraViewModel>>("/api/leituras?imovelId=3");
        Assert.Equal(0, pagina!.TotalItems);
    }
}
