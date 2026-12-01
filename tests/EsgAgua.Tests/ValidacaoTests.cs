using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EsgAgua.Api.Models;

namespace EsgAgua.Tests;

/// <summary>
/// O ValidacaoFilter barra a requisição antes de chegar no Service,
/// então estes testes não precisam de banco.
/// </summary>
public class ValidacaoTests : IClassFixture<EsgAguaApiFactory>
{
    private readonly HttpClient _client;

    public ValidacaoTests(EsgAguaApiFactory factory)
    {
        // Admin: passa pela autorização de todos os endpoints e chega na validação.
        _client = factory.CriarCliente(PerfilUsuario.Admin);
    }

    [Fact]
    public async Task ListarLeituras_ComPaginacaoInvalida_Retorna400ComOsDoisCampos()
    {
        var response = await _client.GetAsync("/api/leituras?page=0&pageSize=500");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var erros = await LerErrosAsync(response);
        Assert.True(erros.ContainsKey("page"));
        Assert.True(erros.ContainsKey("pageSize"));
    }

    [Fact]
    public async Task RegistrarLeitura_ComValoresForaDosLimites_Retorna400()
    {
        var response = await _client.PostAsJsonAsync("/api/leituras", new
        {
            imovelId = 0,
            volumeLitros = -5,
            vazaoLitrosMin = 9999,
            dataHora = DateTime.UtcNow.AddDays(2)
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var erros = await LerErrosAsync(response);
        Assert.True(erros.ContainsKey("imovelId"));
        Assert.True(erros.ContainsKey("volumeLitros"));
        Assert.True(erros.ContainsKey("vazaoLitrosMin"));
        Assert.True(erros.ContainsKey("dataHora"));
    }

    [Fact]
    public async Task Relatorio_ComFimAntesDoInicio_Retorna400()
    {
        var response = await _client.GetAsync("/api/relatorios/regioes/1?inicio=2026-11-20&fim=2026-11-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await LerErrosAsync(response)).ContainsKey("fim"));
    }

    [Fact]
    public async Task Relatorio_SemDatas_Retorna400()
    {
        var response = await _client.GetAsync("/api/relatorios/regioes/1");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var erros = await LerErrosAsync(response);
        Assert.True(erros.ContainsKey("inicio"));
        Assert.True(erros.ContainsKey("fim"));
    }

    private static async Task<Dictionary<string, string[]>> LerErrosAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("errors")
            .EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(v => v.GetString()!).ToArray());
    }
}
