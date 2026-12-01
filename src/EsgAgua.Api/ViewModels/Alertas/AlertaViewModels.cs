using EsgAgua.Api.Models;
using EsgAgua.Api.ViewModels.Comum;

namespace EsgAgua.Api.ViewModels.Alertas;

public class AlertaViewModel
{
    public long Id { get; init; }
    public int ImovelId { get; init; }
    public string ImovelNome { get; init; } = string.Empty;
    public long LeituraId { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public string Severidade { get; init; } = string.Empty;
    public string Mensagem { get; init; } = string.Empty;
    public DateTime DataHora { get; init; }
    public bool Resolvido { get; init; }
    public DateTime? ResolvidoEm { get; init; }
}

/// <summary>Filtros do GET /api/alertas.</summary>
public class FiltroAlertasQuery : PaginacaoQuery
{
    /// <summary>true = só resolvidos, false = só pendentes, vazio = todos.</summary>
    public bool? Resolvido { get; set; }

    public int? ImovelId { get; set; }

    public TipoAlerta? Tipo { get; set; }
}
