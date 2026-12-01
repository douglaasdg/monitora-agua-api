namespace EsgAgua.Api.Services.Clima;

/// <summary>Resumo da chuva de um período em um ponto (latitude/longitude).</summary>
public record DadosChuva(double TotalMm, double MediaDiariaMm, int DiasComDados, int DiasSemChuva);

/// <summary>
/// Integração externa de clima. A interface isola a API de terceiros:
/// o RelatorioService não sabe que é a Open-Meteo, e nos testes ela vira um fake.
/// </summary>
public interface IClimaService
{
    /// <summary>Retorna null quando a API externa falha ou não tem dados (o chamador segue sem a chuva).</summary>
    Task<DadosChuva?> ObterChuvaAsync(double latitude, double longitude, DateOnly inicio, DateOnly fim, CancellationToken ct);
}
