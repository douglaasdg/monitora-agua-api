using System.Net;
using System.Net.Http.Json;
using EsgAgua.Api.Models;
using EsgAgua.Api.ViewModels.Alertas;
using EsgAgua.Api.ViewModels.Leituras;

namespace EsgAgua.Tests.Controllers;

public class AlertasControllerTests : IClassFixture<EsgAguaApiFactory>
{
    private readonly HttpClient _client;

    public AlertasControllerTests(EsgAguaApiFactory factory)
    {
        _client = factory.CriarCliente(PerfilUsuario.Admin);
    }

    [Fact]
    public async Task Get_ReturnsHttpStatusCode200()
    {
        // Arrange
        var request = "/api/alertas?resolvido=false&page=1&pageSize=10";

        // Act
        var response = await _client.GetAsync(request);

        // Assert
        response.EnsureSuccessStatusCode(); // Esta linha verifica se o status code é 200
    }

    [Fact]
    public async Task Patch_Resolver_ReturnsHttpStatusCode200_EDepois409()
    {
        // Arrange: 700 L num dia em imóvel com limite de 600 L gera alerta de desperdício.
        var registro = await _client.PostAsJsonAsync("/api/leituras", new
        {
            imovelId = 1,
            dataHora = DateTime.UtcNow.Date.AddDays(-2).AddHours(15),
            volumeLitros = 700,
            vazaoLitrosMin = 10
        });
        registro.EnsureSuccessStatusCode();
        var resultado = await registro.Content.ReadFromJsonAsync<RegistroLeituraResultadoViewModel>();
        var alerta = Assert.Single(resultado!.AlertasGerados);
        Assert.Equal("Desperdicio", alerta.Tipo);

        // Act
        var response = await _client.PatchAsync($"/api/alertas/{alerta.Id}/resolver", content: null);

        // Assert
        response.EnsureSuccessStatusCode();
        var resolvido = await response.Content.ReadFromJsonAsync<AlertaViewModel>();
        Assert.True(resolvido!.Resolvido);
        Assert.NotNull(resolvido.ResolvidoEm);

        var deNovo = await _client.PatchAsync($"/api/alertas/{alerta.Id}/resolver", content: null);
        Assert.Equal(HttpStatusCode.Conflict, deNovo.StatusCode);
    }

    [Fact]
    public async Task Patch_AlertaInexistente_Retorna404()
    {
        var response = await _client.PatchAsync("/api/alertas/999999/resolver", content: null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
