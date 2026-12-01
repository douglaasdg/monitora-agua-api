using System.Net;
using System.Net.Http.Json;
using EsgAgua.Api.Models;
using EsgAgua.Api.ViewModels.Relatorios;
using EsgAgua.Tests.Fakes;

namespace EsgAgua.Tests.Controllers;

public class RelatoriosControllerTests : IClassFixture<EsgAguaApiFactory>
{
    private readonly HttpClient _client;

    private static readonly DateOnly Hoje = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));

    public RelatoriosControllerTests(EsgAguaApiFactory factory)
    {
        _client = factory.CriarCliente(PerfilUsuario.Admin);
    }

    [Fact]
    public async Task Get_ReturnsHttpStatusCode200()
    {
        // Arrange
        var request = $"/api/relatorios/regioes/1?inicio={Hoje.AddDays(-19):yyyy-MM-dd}&fim={Hoje:yyyy-MM-dd}";

        // Act
        var response = await _client.GetAsync(request);

        // Assert
        response.EnsureSuccessStatusCode(); // Esta linha verifica se o status code é 200
    }

    [Fact]
    public async Task Get_CruzaConsumoComChuvaEMontaPlano()
    {
        // 1.000 L ontem às 11h de Brasília (14h UTC) no imóvel 2 (limite de 400 L/dia).
        var ontem = Hoje.AddDays(-1);
        var leitura = await _client.PostAsJsonAsync("/api/leituras", new
        {
            imovelId = 2,
            dataHora = ontem.ToDateTime(new TimeOnly(14, 0), DateTimeKind.Utc),
            volumeLitros = 1000,
            vazaoLitrosMin = 12
        });
        leitura.EnsureSuccessStatusCode();
        var relatorio = await _client.GetFromJsonAsync<RelatorioRegiaoViewModel>(
            $"/api/relatorios/regioes/1?inicio={ontem:yyyy-MM-dd}&fim={ontem:yyyy-MM-dd}");

        Assert.NotNull(relatorio);
        Assert.Equal("São Paulo - Zona Sul", relatorio.Regiao);

        // A chuva veio do fake (a integração foi trocada nos testes).
        Assert.True(relatorio.Chuva.Disponivel);
        Assert.Equal(ClimaServiceFake.ChuvaFixa.TotalMm, relatorio.Chuva.TotalMm);

        // Limite total = 600 + 400 L; consumo = 1.000 L → 100% (não passa); período seco → Moderado.
        Assert.Equal(1000, relatorio.ConsumoTotalLitros);
        Assert.Equal("Moderado", relatorio.RiscoHidrico);

        var imovel2 = Assert.Single(relatorio.Imoveis, i => i.ImovelId == 2);
        Assert.Equal(250, imovel2.PercentualDoLimite);
        Assert.Contains(relatorio.PlanoDeMitigacao, p => p.Contains("Apartamento Santo Amaro"));
        Assert.Contains(relatorio.PlanoDeMitigacao, p => p.StartsWith("Período seco"));
    }

    [Fact]
    public async Task Get_RegiaoInexistente_Retorna404()
    {
        var response = await _client.GetAsync($"/api/relatorios/regioes/999?inicio={Hoje:yyyy-MM-dd}&fim={Hoje:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
