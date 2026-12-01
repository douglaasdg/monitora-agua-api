using EsgAgua.Api.Services.Clima;

namespace EsgAgua.Tests.Fakes;

/// <summary>
/// Substitui a Open-Meteo nos testes: resposta fixa, sem internet, sem depender do tempo que fez.
/// 30 mm em 20 dias (1,5 mm/dia) = período seco, para exercitar o risco e o plano de mitigação.
/// </summary>
public class ClimaServiceFake : IClimaService
{
    public static readonly DadosChuva ChuvaFixa = new(TotalMm: 30, MediaDiariaMm: 1.5, DiasComDados: 20, DiasSemChuva: 15);

    public Task<DadosChuva?> ObterChuvaAsync(double latitude, double longitude, DateOnly inicio, DateOnly fim, CancellationToken ct) =>
        Task.FromResult<DadosChuva?>(ChuvaFixa);
}
