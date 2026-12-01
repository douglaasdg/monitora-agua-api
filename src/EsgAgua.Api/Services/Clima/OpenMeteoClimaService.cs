using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsgAgua.Api.Services.Comum;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace EsgAgua.Api.Services.Clima;

/// <summary>
/// Consulta a chuva diária na Open-Meteo Historical Weather API (gratuita, sem chave):
/// GET /v1/archive?latitude=..&amp;longitude=..&amp;start_date=..&amp;end_date=..&amp;daily=precipitation_sum
///
/// - HttpClient tipado: criado pelo IHttpClientFactory com BaseAddress e Timeout do appsettings.
/// - Cache em memória: a mesma região e período não chamam a API de novo por algumas horas.
/// - Fallback: qualquer falha (timeout, erro HTTP, JSON inválido) vira null e um log de aviso;
///   o relatório continua sem os dados de chuva.
/// </summary>
public class OpenMeteoClimaService : IClimaService
{
    /// <summary>Abaixo disso o dia conta como "sem chuva".</summary>
    private const double LimiteDiaSemChuvaMm = 1.0;

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly OpenMeteoOptions _options;
    private readonly ILogger<OpenMeteoClimaService> _logger;

    public OpenMeteoClimaService(
        HttpClient http,
        IMemoryCache cache,
        IOptions<OpenMeteoOptions> options,
        ILogger<OpenMeteoClimaService> logger)
    {
        _http = http;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<DadosChuva?> ObterChuvaAsync(
        double latitude, double longitude, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        // A API não tem dados do futuro: corta o período em "hoje".
        var hoje = FusoHorario.HojeEmBrasilia();
        if (inicio > hoje)
        {
            return null;
        }
        var fimConsulta = fim > hoje ? hoje : fim;

        var chaveCache = string.Create(CultureInfo.InvariantCulture,
            $"chuva:{latitude:F4}:{longitude:F4}:{inicio:yyyy-MM-dd}:{fimConsulta:yyyy-MM-dd}");

        if (_cache.TryGetValue(chaveCache, out DadosChuva? emCache))
        {
            return emCache;
        }

        var url = string.Create(CultureInfo.InvariantCulture,
            $"v1/archive?latitude={latitude}&longitude={longitude}&start_date={inicio:yyyy-MM-dd}&end_date={fimConsulta:yyyy-MM-dd}&daily=precipitation_sum&timezone=America%2FSao_Paulo");

        try
        {
            var resposta = await _http.GetFromJsonAsync<RespostaOpenMeteo>(url, ct);
            var valores = resposta?.Daily?.PrecipitationSum?
                .Where(v => v.HasValue)
                .Select(v => v!.Value)
                .ToList();

            // O arquivo histórico tem alguns dias de atraso: dias recentes vêm null.
            if (valores is null || valores.Count == 0)
            {
                _logger.LogWarning("Open-Meteo sem dados de chuva para {Inicio}..{Fim}", inicio, fimConsulta);
                return null;
            }

            var total = valores.Sum();
            var dados = new DadosChuva(
                TotalMm: Math.Round(total, 1),
                MediaDiariaMm: Math.Round(total / valores.Count, 2),
                DiasComDados: valores.Count,
                DiasSemChuva: valores.Count(v => v < LimiteDiaSemChuvaMm));

            _cache.Set(chaveCache, dados, TimeSpan.FromHours(_options.CacheHoras));
            return dados;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or TaskCanceledException or JsonException or NotSupportedException)
        {
            // TaskCanceledException aqui = timeout do HttpClient (o cliente não cancelou).
            _logger.LogWarning(ex, "Falha ao consultar a Open-Meteo; relatório segue sem dados de chuva");
            return null;
        }
    }

    // Formato da resposta: { "daily": { "time": ["2026-11-01", ...], "precipitation_sum": [0.0, 3.2, null, ...] } }
    private sealed record RespostaOpenMeteo(
        [property: JsonPropertyName("daily")] DiarioOpenMeteo? Daily);

    private sealed record DiarioOpenMeteo(
        [property: JsonPropertyName("time")] List<string>? Time,
        [property: JsonPropertyName("precipitation_sum")] List<double?>? PrecipitationSum);
}
