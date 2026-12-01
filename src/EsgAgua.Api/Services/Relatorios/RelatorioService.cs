using EsgAgua.Api.Data;
using EsgAgua.Api.Models;
using EsgAgua.Api.Services.Clima;
using EsgAgua.Api.Services.Comum;
using EsgAgua.Api.ViewModels.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace EsgAgua.Api.Services.Relatorios;

public interface IRelatorioService
{
    /// <summary>Retorna null se a região não existe.</summary>
    Task<RelatorioRegiaoViewModel?> GerarPorRegiaoAsync(int regiaoId, DateOnly inicio, DateOnly fim, CancellationToken ct);
}

/// <summary>
/// Relatório de impacto hídrico da região: consumo agregado x limites dos imóveis x chuva do período
/// (Open-Meteo), com classificação de risco e plano de mitigação gerado por regras.
/// </summary>
public class RelatorioService : IRelatorioService
{
    // Abaixo de 2 mm/dia em média o período é considerado seco; acima de 5 mm/dia, chuvoso.
    private const double ChuvaMediaPeriodoSecoMm = 2.0;
    private const double ChuvaMediaPeriodoChuvosoMm = 5.0;

    private readonly EsgAguaDbContext _db;
    private readonly IClimaService _clima;

    public RelatorioService(EsgAguaDbContext db, IClimaService clima)
    {
        _db = db;
        _clima = clima;
    }

    public async Task<RelatorioRegiaoViewModel?> GerarPorRegiaoAsync(int regiaoId, DateOnly inicio, DateOnly fim, CancellationToken ct)
    {
        var regiao = await _db.Regioes
            .AsNoTracking()
            .Where(r => r.Id == regiaoId)
            .Select(r => new { r.Id, r.Nome, r.Latitude, r.Longitude })
            .FirstOrDefaultAsync(ct);

        if (regiao is null)
        {
            return null;
        }

        var dias = fim.DayNumber - inicio.DayNumber + 1;
        var inicioUtc = FusoHorario.InicioDoDiaUtc(inicio);
        var fimUtc = FusoHorario.InicioDoDiaUtc(fim.AddDays(1));

        var imoveis = await _db.Imoveis
            .AsNoTracking()
            .Where(i => i.RegiaoId == regiaoId)
            .OrderBy(i => i.Nome)
            .Select(i => new { i.Id, i.Nome, i.Tipo, i.LimiteDiarioLitros })
            .ToListAsync(ct);

        // Agregações feitas no banco (GROUP BY + SUM/COUNT): só os totais vêm para a API.
        var consumoPorImovel = await _db.Leituras
            .AsNoTracking()
            .Where(l => l.Imovel!.RegiaoId == regiaoId && l.DataHora >= inicioUtc && l.DataHora < fimUtc)
            .GroupBy(l => l.ImovelId)
            .Select(g => new { ImovelId = g.Key, Total = g.Sum(l => l.VolumeLitros) })
            .ToDictionaryAsync(x => x.ImovelId, x => x.Total, ct);

        var alertasPorImovel = await _db.Alertas
            .AsNoTracking()
            .Where(a => a.Imovel!.RegiaoId == regiaoId && a.DataHora >= inicioUtc && a.DataHora < fimUtc)
            .GroupBy(a => new { a.ImovelId, a.Tipo })
            .Select(g => new { g.Key.ImovelId, g.Key.Tipo, Quantidade = g.Count() })
            .ToListAsync(ct);

        var vazamentosPendentes = await _db.Alertas
            .AsNoTracking()
            .CountAsync(a => a.Imovel!.RegiaoId == regiaoId && a.Tipo == TipoAlerta.Vazamento && !a.Resolvido, ct);

        // Integração externa: chuva do período na região. Se falhar, vem null e o relatório segue.
        var chuva = await _clima.ObterChuvaAsync(regiao.Latitude, regiao.Longitude, inicio, fim, ct);

        int ContarAlertas(int imovelId, TipoAlerta tipo) =>
            alertasPorImovel.Where(a => a.ImovelId == imovelId && a.Tipo == tipo).Sum(a => a.Quantidade);

        var consumoImoveis = imoveis.Select(i =>
        {
            var total = consumoPorImovel.GetValueOrDefault(i.Id);
            var mediaDiaria = total / dias;
            return new ConsumoImovelViewModel
            {
                ImovelId = i.Id,
                Nome = i.Nome,
                Tipo = i.Tipo.ToString(),
                ConsumoTotalLitros = Math.Round(total, 1),
                MediaDiariaLitros = Math.Round(mediaDiaria, 1),
                LimiteDiarioLitros = i.LimiteDiarioLitros,
                PercentualDoLimite = i.LimiteDiarioLitros > 0 ? Math.Round(mediaDiaria / i.LimiteDiarioLitros * 100, 1) : 0,
                AlertasVazamento = ContarAlertas(i.Id, TipoAlerta.Vazamento),
                AlertasDesperdicio = ContarAlertas(i.Id, TipoAlerta.Desperdicio)
            };
        }).ToList();

        var consumoTotal = consumoImoveis.Sum(i => i.ConsumoTotalLitros);
        var limiteTotal = imoveis.Sum(i => i.LimiteDiarioLitros) * dias;
        var percentualDoLimite = limiteTotal > 0 ? Math.Round(consumoTotal / limiteTotal * 100, 1) : 0;

        return new RelatorioRegiaoViewModel
        {
            RegiaoId = regiao.Id,
            Regiao = regiao.Nome,
            Inicio = inicio,
            Fim = fim,
            Dias = dias,
            ConsumoTotalLitros = Math.Round(consumoTotal, 1),
            LimiteTotalLitros = limiteTotal,
            PercentualDoLimite = percentualDoLimite,
            AlertasVazamento = consumoImoveis.Sum(i => i.AlertasVazamento),
            AlertasDesperdicio = consumoImoveis.Sum(i => i.AlertasDesperdicio),
            VazamentosPendentes = vazamentosPendentes,
            Chuva = MontarChuva(chuva, dias),
            RiscoHidrico = ClassificarRisco(percentualDoLimite, chuva),
            Imoveis = consumoImoveis,
            PlanoDeMitigacao = MontarPlano(consumoImoveis, vazamentosPendentes, chuva)
        };
    }

    private static ChuvaViewModel MontarChuva(DadosChuva? chuva, int diasPeriodo)
    {
        if (chuva is null)
        {
            return new ChuvaViewModel
            {
                Disponivel = false,
                Aviso = "Dados de chuva indisponíveis (API externa fora do ar, período futuro ou ainda não publicado). " +
                        "O risco foi calculado só pelo consumo."
            };
        }

        return new ChuvaViewModel
        {
            Disponivel = true,
            TotalMm = chuva.TotalMm,
            MediaDiariaMm = chuva.MediaDiariaMm,
            DiasComDados = chuva.DiasComDados,
            DiasSemChuva = chuva.DiasSemChuva,
            Aviso = chuva.DiasComDados < diasPeriodo
                ? $"A Open-Meteo publica o histórico com alguns dias de atraso: só {chuva.DiasComDados} de {diasPeriodo} dias têm dados."
                : null
        };
    }

    /// <summary>
    /// Alto: consumo acima do limite em período seco.
    /// Moderado: só um dos dois (ou consumo acima do limite sem dados de chuva).
    /// Baixo: consumo dentro do limite e chuva normal.
    /// </summary>
    private static string ClassificarRisco(double percentualDoLimite, DadosChuva? chuva)
    {
        var consumoAcima = percentualDoLimite > 100;
        var periodoSeco = chuva is not null && chuva.MediaDiariaMm < ChuvaMediaPeriodoSecoMm;

        return (consumoAcima, periodoSeco) switch
        {
            (true, true) => "Alto",
            (true, false) or (false, true) => "Moderado",
            _ => "Baixo"
        };
    }

    private static List<string> MontarPlano(
        IReadOnlyList<ConsumoImovelViewModel> imoveis, int vazamentosPendentes, DadosChuva? chuva)
    {
        var plano = new List<string>();

        if (vazamentosPendentes > 0)
        {
            plano.Add($"Há {vazamentosPendentes} alerta(s) de vazamento sem resolução: inspecionar encanamento, " +
                      "caixa d'água e descargas dos imóveis afetados e resolver os alertas.");
        }

        foreach (var imovel in imoveis.Where(i => i.PercentualDoLimite > 100))
        {
            plano.Add($"{imovel.Nome}: média de {imovel.MediaDiariaLitros:0} L/dia, {imovel.PercentualDoLimite:0}% do limite. " +
                      "Revisar hábitos de uso e instalar arejadores e redutores de vazão.");
        }

        if (chuva is not null && chuva.MediaDiariaMm < ChuvaMediaPeriodoSecoMm)
        {
            plano.Add($"Período seco (média de {chuva.MediaDiariaMm:0.0} mm/dia, {chuva.DiasSemChuva} dias sem chuva): " +
                      "reforçar campanhas de economia e priorizar reuso de água cinza.");
        }
        else if (chuva is not null && chuva.MediaDiariaMm >= ChuvaMediaPeriodoChuvosoMm)
        {
            plano.Add($"Período chuvoso (média de {chuva.MediaDiariaMm:0.0} mm/dia): oportunidade de captar água da chuva " +
                      "em cisternas para usos não potáveis (limpeza, jardim, descargas).");
        }

        if (plano.Count == 0)
        {
            plano.Add("Consumo dentro dos limites e sem vazamentos pendentes: manter o monitoramento.");
        }

        return plano;
    }
}
