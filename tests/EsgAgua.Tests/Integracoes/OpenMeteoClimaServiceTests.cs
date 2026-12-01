using System.Net;
using System.Text;
using EsgAgua.Api.Services.Clima;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EsgAgua.Tests.Integracoes;

/// <summary>
/// Testes unitários da integração com a Open-Meteo, sem internet: o HttpClient recebe um
/// handler falso que devolve a resposta que o teste quiser (ou uma falha).
/// </summary>
public class OpenMeteoClimaServiceTests
{
    private static readonly DateOnly Inicio = new(2026, 11, 1);
    private static readonly DateOnly Fim = new(2026, 11, 4);

    [Fact]
    public async Task RespostaValida_SomaAChuvaEIgnoraDiasSemDados()
    {
        // 4 dias pedidos; o último ainda não publicado (null).
        var handler = new HandlerFalso(HttpStatusCode.OK,
            """{"daily":{"time":["2026-11-01","2026-11-02","2026-11-03","2026-11-04"],"precipitation_sum":[0.0,12.4,0.6,null]}}""");
        var servico = CriarServico(handler);

        var chuva = await servico.ObterChuvaAsync(-23.65, -46.70, Inicio, Fim, CancellationToken.None);

        Assert.NotNull(chuva);
        Assert.Equal(13.0, chuva.TotalMm);
        Assert.Equal(3, chuva.DiasComDados);
        Assert.Equal(2, chuva.DiasSemChuva); // 0,0 e 0,6 mm ficam abaixo de 1 mm
        Assert.Contains("daily=precipitation_sum", handler.UltimaUrl);
        Assert.Contains("start_date=2026-11-01", handler.UltimaUrl);
    }

    [Fact]
    public async Task MesmaConsulta_UsaOCacheENaoChamaAApiDeNovo()
    {
        var handler = new HandlerFalso(HttpStatusCode.OK,
            """{"daily":{"time":["2026-11-01"],"precipitation_sum":[5.0]}}""");
        var servico = CriarServico(handler);

        await servico.ObterChuvaAsync(-23.65, -46.70, Inicio, Fim, CancellationToken.None);
        await servico.ObterChuvaAsync(-23.65, -46.70, Inicio, Fim, CancellationToken.None);

        Assert.Equal(1, handler.Chamadas);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.OK, "isto não é json")]
    [InlineData(HttpStatusCode.OK, """{"daily":{"time":[],"precipitation_sum":[]}}""")]
    public async Task ApiComErroOuSemDados_DevolveNullSemLancarExcecao(HttpStatusCode status, string corpo)
    {
        var servico = CriarServico(new HandlerFalso(status, corpo));

        var chuva = await servico.ObterChuvaAsync(-23.65, -46.70, Inicio, Fim, CancellationToken.None);

        Assert.Null(chuva);
    }

    [Fact]
    public async Task ApiForaDoAr_DevolveNull()
    {
        var servico = CriarServico(new HandlerFalso(new HttpRequestException("conexão recusada")));

        Assert.Null(await servico.ObterChuvaAsync(-23.65, -46.70, Inicio, Fim, CancellationToken.None));
    }

    [Fact]
    public async Task PeriodoNoFuturo_NemChamaAApi()
    {
        var handler = new HandlerFalso(HttpStatusCode.OK, "{}");
        var servico = CriarServico(handler);
        var amanha = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);

        Assert.Null(await servico.ObterChuvaAsync(-23.65, -46.70, amanha, amanha.AddDays(1), CancellationToken.None));
        Assert.Equal(0, handler.Chamadas);
    }

    private static OpenMeteoClimaService CriarServico(HandlerFalso handler) => new(
        new HttpClient(handler) { BaseAddress = new Uri("https://archive-api.open-meteo.com/") },
        new MemoryCache(new MemoryCacheOptions()),
        Options.Create(new OpenMeteoOptions()),
        NullLogger<OpenMeteoClimaService>.Instance);

    private sealed class HandlerFalso : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _corpo = string.Empty;
        private readonly Exception? _falha;

        public HandlerFalso(HttpStatusCode status, string corpo)
        {
            _status = status;
            _corpo = corpo;
        }

        public HandlerFalso(Exception falha)
        {
            _falha = falha;
        }

        public int Chamadas { get; private set; }
        public string UltimaUrl { get; private set; } = string.Empty;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Chamadas++;
            UltimaUrl = request.RequestUri!.ToString();
            if (_falha is not null)
            {
                throw _falha;
            }

            return Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new StringContent(_corpo, Encoding.UTF8, "application/json")
            });
        }
    }
}
