using EsgAgua.Api.Data;
using EsgAgua.Api.Services.Comum;
using EsgAgua.Api.ViewModels.Alertas;
using EsgAgua.Api.ViewModels.Comum;
using Microsoft.EntityFrameworkCore;

namespace EsgAgua.Api.Services.Alertas;

public enum ResultadoResolucao
{
    Resolvido,
    NaoEncontrado,
    JaResolvido
}

public interface IAlertaService
{
    Task<PaginaViewModel<AlertaViewModel>> ListarAsync(FiltroAlertasQuery filtro, CancellationToken ct);

    Task<(ResultadoResolucao Resultado, AlertaViewModel? Alerta)> ResolverAsync(long id, CancellationToken ct);
}

public class AlertaService : IAlertaService
{
    private readonly EsgAguaDbContext _db;
    private readonly IUsuarioAtual _usuarioAtual;

    public AlertaService(EsgAguaDbContext db, IUsuarioAtual usuarioAtual)
    {
        _db = db;
        _usuarioAtual = usuarioAtual;
    }

    public async Task<PaginaViewModel<AlertaViewModel>> ListarAsync(FiltroAlertasQuery filtro, CancellationToken ct)
    {
        var usuarioId = _usuarioAtual.UsuarioIdFiltro;
        var query = _db.Alertas.AsNoTracking();

        if (usuarioId is not null)
        {
            query = query.Where(a => a.Imovel!.UsuarioId == usuarioId);
        }
        if (filtro.Resolvido is not null)
        {
            query = query.Where(a => a.Resolvido == filtro.Resolvido);
        }
        if (filtro.ImovelId is not null)
        {
            query = query.Where(a => a.ImovelId == filtro.ImovelId);
        }
        if (filtro.Tipo is not null)
        {
            query = query.Where(a => a.Tipo == filtro.Tipo);
        }

        return await query
            .OrderByDescending(a => a.DataHora)
            .ThenByDescending(a => a.Id)
            .Select(a => new AlertaViewModel
            {
                Id = a.Id,
                ImovelId = a.ImovelId,
                ImovelNome = a.Imovel!.Nome,
                LeituraId = a.LeituraId,
                Tipo = a.Tipo.ToString(),
                Severidade = a.Severidade.ToString(),
                Mensagem = a.Mensagem,
                DataHora = FusoHorario.ComoUtc(a.DataHora),
                Resolvido = a.Resolvido,
                ResolvidoEm = a.ResolvidoEm == null ? null : FusoHorario.ComoUtc(a.ResolvidoEm.Value)
            })
            .ToPaginaAsync(filtro, ct);
    }

    public async Task<(ResultadoResolucao Resultado, AlertaViewModel? Alerta)> ResolverAsync(long id, CancellationToken ct)
    {
        // Aqui o rastreamento (tracking) é necessário, porque o alerta vai ser alterado.
        var alerta = await _db.Alertas
            .Include(a => a.Imovel)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        if (alerta is null)
        {
            return (ResultadoResolucao.NaoEncontrado, null);
        }
        if (alerta.Resolvido)
        {
            return (ResultadoResolucao.JaResolvido, null);
        }

        alerta.Resolvido = true;
        alerta.ResolvidoEm = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return (ResultadoResolucao.Resolvido, new AlertaViewModel
        {
            Id = alerta.Id,
            ImovelId = alerta.ImovelId,
            ImovelNome = alerta.Imovel?.Nome ?? string.Empty,
            LeituraId = alerta.LeituraId,
            Tipo = alerta.Tipo.ToString(),
            Severidade = alerta.Severidade.ToString(),
            Mensagem = alerta.Mensagem,
            DataHora = FusoHorario.ComoUtc(alerta.DataHora),
            Resolvido = alerta.Resolvido,
            ResolvidoEm = FusoHorario.ComoUtc(alerta.ResolvidoEm.Value)
        });
    }
}
