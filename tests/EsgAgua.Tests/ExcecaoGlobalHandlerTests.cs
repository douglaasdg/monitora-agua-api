using System.Net;
using System.Text.Json;
using EsgAgua.Api.Models;
using EsgAgua.Api.Services.Leituras;
using EsgAgua.Api.ViewModels.Comum;
using EsgAgua.Api.ViewModels.Leituras;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EsgAgua.Tests;

public class ExcecaoGlobalHandlerTests : IClassFixture<EsgAguaApiFactory>
{
    private const string MensagemInterna = "detalhe interno que não pode vazar";

    private readonly EsgAguaApiFactory _factory;

    public ExcecaoGlobalHandlerTests(EsgAguaApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ErroInesperado_Retorna500EmProblemDetailsSemVazarAMensagem()
    {
        // Troca o service real por um que sempre explode.
        var factoryComFalha = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddScoped<ILeituraService, LeituraServiceQueFalha>()));
        var client = EsgAguaApiFactory.Autenticar(
            factoryComFalha.CreateClient(), factoryComFalha.Services, PerfilUsuario.Admin);

        var response = await client.GetAsync("/api/leituras");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var corpo = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(MensagemInterna, corpo);

        using var json = JsonDocument.Parse(corpo);
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task RotaInexistente_Retorna404EmProblemDetails()
    {
        var response = await _factory.CreateClient().GetAsync("/api/rota-que-nao-existe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private sealed class LeituraServiceQueFalha : ILeituraService
    {
        public Task<RegistroLeituraResultadoViewModel?> RegistrarAsync(RegistrarLeituraViewModel dados, CancellationToken ct) =>
            throw new InvalidOperationException(MensagemInterna);

        public Task<LeituraViewModel?> ObterPorIdAsync(long id, CancellationToken ct) =>
            throw new InvalidOperationException(MensagemInterna);

        public Task<PaginaViewModel<LeituraViewModel>> ListarAsync(FiltroLeiturasQuery filtro, CancellationToken ct) =>
            throw new InvalidOperationException(MensagemInterna);
    }
}
