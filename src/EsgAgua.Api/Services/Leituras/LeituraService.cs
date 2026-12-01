using EsgAgua.Api.Data;
using EsgAgua.Api.Models;
using EsgAgua.Api.Services.Comum;
using EsgAgua.Api.ViewModels.Alertas;
using EsgAgua.Api.ViewModels.Comum;
using EsgAgua.Api.ViewModels.Leituras;
using Microsoft.EntityFrameworkCore;

namespace EsgAgua.Api.Services.Leituras;

public interface ILeituraService
{
    /// <summary>Grava a leitura e gera os alertas. Retorna null se o imóvel não existe (ou não é do usuário).</summary>
    Task<RegistroLeituraResultadoViewModel?> RegistrarAsync(RegistrarLeituraViewModel dados, CancellationToken ct);

    Task<LeituraViewModel?> ObterPorIdAsync(long id, CancellationToken ct);

    Task<PaginaViewModel<LeituraViewModel>> ListarAsync(FiltroLeiturasQuery filtro, CancellationToken ct);
}

/// <summary>
/// Regra principal do sistema: cada leitura do sensor é analisada na hora
/// e pode disparar alertas de vazamento ou de desperdício.
/// </summary>
public class LeituraService : ILeituraService
{
    // Vazamento: vazão contínua de madrugada (0h às 5h de Brasília), quando ninguém deveria estar usando água.
    private const int HoraFimMadrugada = 5;
    private const int LeiturasSeguidasParaVazamento = 3;

    private readonly EsgAguaDbContext _db;
    private readonly IUsuarioAtual _usuarioAtual;

    public LeituraService(EsgAguaDbContext db, IUsuarioAtual usuarioAtual)
    {
        _db = db;
        _usuarioAtual = usuarioAtual;
    }

    public async Task<RegistroLeituraResultadoViewModel?> RegistrarAsync(RegistrarLeituraViewModel dados, CancellationToken ct)
    {
        var usuarioId = _usuarioAtual.UsuarioIdFiltro;
        var imovel = await _db.Imoveis
            .AsNoTracking()
            .Where(i => i.Id == dados.ImovelId && (usuarioId == null || i.UsuarioId == usuarioId))
            .Select(i => new { i.Id, i.Nome, i.LimiteDiarioLitros })
            .FirstOrDefaultAsync(ct);

        if (imovel is null)
        {
            return null;
        }

        var leitura = new Leitura
        {
            ImovelId = imovel.Id,
            DataHora = dados.DataHora.HasValue ? FusoHorario.NormalizarParaUtc(dados.DataHora.Value) : DateTime.UtcNow,
            VolumeLitros = dados.VolumeLitros,
            VazaoLitrosMin = dados.VazaoLitrosMin
        };

        var alertas = new List<Alerta>();

        var vazamento = await AvaliarVazamentoAsync(leitura, ct);
        if (vazamento is not null)
        {
            alertas.Add(vazamento);
        }

        var desperdicio = await AvaliarDesperdicioAsync(leitura, imovel.LimiteDiarioLitros, ct);
        if (desperdicio is not null)
        {
            alertas.Add(desperdicio);
        }

        // Um único SaveChanges grava a leitura e os alertas na mesma transação.
        _db.Leituras.Add(leitura);
        _db.Alertas.AddRange(alertas);
        await _db.SaveChangesAsync(ct);

        return new RegistroLeituraResultadoViewModel
        {
            Leitura = ParaViewModel(leitura, imovel.Nome),
            AlertasGerados = alertas.Select(a => new AlertaViewModel
            {
                Id = a.Id,
                ImovelId = a.ImovelId,
                ImovelNome = imovel.Nome,
                LeituraId = leitura.Id,
                Tipo = a.Tipo.ToString(),
                Severidade = a.Severidade.ToString(),
                Mensagem = a.Mensagem,
                DataHora = FusoHorario.ComoUtc(a.DataHora),
                Resolvido = a.Resolvido
            }).ToList()
        };
    }

    public async Task<LeituraViewModel?> ObterPorIdAsync(long id, CancellationToken ct)
    {
        var usuarioId = _usuarioAtual.UsuarioIdFiltro;
        return await _db.Leituras
            .AsNoTracking()
            .Where(l => l.Id == id && (usuarioId == null || l.Imovel!.UsuarioId == usuarioId))
            .Select(l => new LeituraViewModel
            {
                Id = l.Id,
                ImovelId = l.ImovelId,
                ImovelNome = l.Imovel!.Nome,
                DataHora = FusoHorario.ComoUtc(l.DataHora),
                VolumeLitros = l.VolumeLitros,
                VazaoLitrosMin = l.VazaoLitrosMin
            })
            .FirstOrDefaultAsync(ct);
    }

    public async Task<PaginaViewModel<LeituraViewModel>> ListarAsync(FiltroLeiturasQuery filtro, CancellationToken ct)
    {
        var usuarioId = _usuarioAtual.UsuarioIdFiltro;
        var query = _db.Leituras.AsNoTracking();

        if (usuarioId is not null)
        {
            query = query.Where(l => l.Imovel!.UsuarioId == usuarioId);
        }
        if (filtro.ImovelId is not null)
        {
            query = query.Where(l => l.ImovelId == filtro.ImovelId);
        }
        if (filtro.Inicio is not null)
        {
            var inicio = FusoHorario.NormalizarParaUtc(filtro.Inicio.Value);
            query = query.Where(l => l.DataHora >= inicio);
        }
        if (filtro.Fim is not null)
        {
            var fim = FusoHorario.NormalizarParaUtc(filtro.Fim.Value);
            query = query.Where(l => l.DataHora < fim);
        }

        // Projeção: o SELECT traz só as colunas do ViewModel (com o nome do imóvel via JOIN).
        return await query
            .OrderByDescending(l => l.DataHora)
            .ThenByDescending(l => l.Id)
            .Select(l => new LeituraViewModel
            {
                Id = l.Id,
                ImovelId = l.ImovelId,
                ImovelNome = l.Imovel!.Nome,
                DataHora = FusoHorario.ComoUtc(l.DataHora),
                VolumeLitros = l.VolumeLitros,
                VazaoLitrosMin = l.VazaoLitrosMin
            })
            .ToPaginaAsync(filtro, ct);
    }

    /// <summary>
    /// Vazamento: a leitura é da madrugada (0h–5h em Brasília) e ela e as 2 anteriores
    /// da mesma madrugada têm vazão maior que zero. Gera no máximo 1 alerta pendente por madrugada.
    /// </summary>
    private async Task<Alerta?> AvaliarVazamentoAsync(Leitura leitura, CancellationToken ct)
    {
        var horarioLocal = FusoHorario.ParaHorarioBrasilia(leitura.DataHora);
        if (horarioLocal.Hour >= HoraFimMadrugada || leitura.VazaoLitrosMin <= 0)
        {
            return null;
        }

        var inicioMadrugadaUtc = FusoHorario.InicioDoDiaUtc(DateOnly.FromDateTime(horarioLocal));

        var vazoesAnteriores = await _db.Leituras
            .AsNoTracking()
            .Where(l => l.ImovelId == leitura.ImovelId
                        && l.DataHora >= inicioMadrugadaUtc
                        && l.DataHora < leitura.DataHora)
            .OrderByDescending(l => l.DataHora)
            .Take(LeiturasSeguidasParaVazamento - 1)
            .Select(l => l.VazaoLitrosMin)
            .ToListAsync(ct);

        if (vazoesAnteriores.Count < LeiturasSeguidasParaVazamento - 1 || vazoesAnteriores.Any(v => v <= 0))
        {
            return null;
        }

        var jaAlertado = await _db.Alertas.AnyAsync(a =>
            a.ImovelId == leitura.ImovelId
            && a.Tipo == TipoAlerta.Vazamento
            && !a.Resolvido
            && a.DataHora >= inicioMadrugadaUtc, ct);
        if (jaAlertado)
        {
            return null;
        }

        var vazaoMinima = vazoesAnteriores.Append(leitura.VazaoLitrosMin).Min();
        var severidade = vazaoMinima switch
        {
            >= 5 => SeveridadeAlerta.Alta,
            >= 1 => SeveridadeAlerta.Media,
            _ => SeveridadeAlerta.Baixa
        };

        return new Alerta
        {
            ImovelId = leitura.ImovelId,
            Leitura = leitura,
            Tipo = TipoAlerta.Vazamento,
            Severidade = severidade,
            Mensagem = $"Possível vazamento: {LeiturasSeguidasParaVazamento} leituras seguidas com vazão de madrugada " +
                       $"(mínima de {vazaoMinima:0.0} L/min).",
            DataHora = leitura.DataHora
        };
    }

    /// <summary>
    /// Desperdício: o consumo do dia (em Brasília), somando esta leitura, passou do limite diário do imóvel.
    /// Gera no máximo 1 alerta de desperdício por imóvel por dia.
    /// </summary>
    private async Task<Alerta?> AvaliarDesperdicioAsync(Leitura leitura, double limiteDiarioLitros, CancellationToken ct)
    {
        if (limiteDiarioLitros <= 0)
        {
            return null;
        }

        var dia = DateOnly.FromDateTime(FusoHorario.ParaHorarioBrasilia(leitura.DataHora));
        var inicioDiaUtc = FusoHorario.InicioDoDiaUtc(dia);
        var fimDiaUtc = FusoHorario.InicioDoDiaUtc(dia.AddDays(1));

        // SUM feito no banco, sem trazer as leituras para a memória.
        var consumoAnterior = await _db.Leituras
            .Where(l => l.ImovelId == leitura.ImovelId && l.DataHora >= inicioDiaUtc && l.DataHora < fimDiaUtc)
            .SumAsync(l => l.VolumeLitros, ct);

        var consumoDia = consumoAnterior + leitura.VolumeLitros;
        if (consumoDia <= limiteDiarioLitros)
        {
            return null;
        }

        var jaAlertado = await _db.Alertas.AnyAsync(a =>
            a.ImovelId == leitura.ImovelId
            && a.Tipo == TipoAlerta.Desperdicio
            && a.DataHora >= inicioDiaUtc
            && a.DataHora < fimDiaUtc, ct);
        if (jaAlertado)
        {
            return null;
        }

        var proporcao = consumoDia / limiteDiarioLitros;
        var severidade = proporcao switch
        {
            >= 1.5 => SeveridadeAlerta.Alta,
            >= 1.2 => SeveridadeAlerta.Media,
            _ => SeveridadeAlerta.Baixa
        };

        return new Alerta
        {
            ImovelId = leitura.ImovelId,
            Leitura = leitura,
            Tipo = TipoAlerta.Desperdicio,
            Severidade = severidade,
            Mensagem = $"Consumo do dia ({consumoDia:0} L) passou do limite de {limiteDiarioLitros:0} L " +
                       $"({proporcao * 100:0}% do limite).",
            DataHora = leitura.DataHora
        };
    }

    private static LeituraViewModel ParaViewModel(Leitura leitura, string imovelNome) => new()
    {
        Id = leitura.Id,
        ImovelId = leitura.ImovelId,
        ImovelNome = imovelNome,
        DataHora = FusoHorario.ComoUtc(leitura.DataHora),
        VolumeLitros = leitura.VolumeLitros,
        VazaoLitrosMin = leitura.VazaoLitrosMin
    };
}
