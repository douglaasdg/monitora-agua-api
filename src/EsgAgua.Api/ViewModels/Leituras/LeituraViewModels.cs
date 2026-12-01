using EsgAgua.Api.ViewModels.Alertas;
using EsgAgua.Api.ViewModels.Comum;

namespace EsgAgua.Api.ViewModels.Leituras;

/// <summary>
/// Corpo do POST /api/leituras, enviado pelo sensor do imóvel.
/// Regras em ViewModels/Validadores/LeituraValidators.
/// </summary>
public class RegistrarLeituraViewModel
{
    public int ImovelId { get; set; }

    /// <summary>Momento da medição em UTC (ISO 8601, ex.: 2026-12-01T05:30:00Z). Se vier vazio, usa a hora atual.</summary>
    public DateTime? DataHora { get; set; }

    /// <summary>Litros consumidos desde a leitura anterior.</summary>
    public double VolumeLitros { get; set; }

    /// <summary>Vazão instantânea em litros por minuto.</summary>
    public double VazaoLitrosMin { get; set; }
}

public class LeituraViewModel
{
    public long Id { get; init; }
    public int ImovelId { get; init; }
    public string ImovelNome { get; init; } = string.Empty;
    public DateTime DataHora { get; init; }
    public double VolumeLitros { get; init; }
    public double VazaoLitrosMin { get; init; }
}

/// <summary>Resposta do POST: a leitura gravada e os alertas que ela disparou (pode ser vazio).</summary>
public class RegistroLeituraResultadoViewModel
{
    public LeituraViewModel Leitura { get; init; } = new();
    public IReadOnlyList<AlertaViewModel> AlertasGerados { get; init; } = Array.Empty<AlertaViewModel>();
}

/// <summary>Filtros do GET /api/leituras.</summary>
public class FiltroLeiturasQuery : PaginacaoQuery
{
    public int? ImovelId { get; set; }

    /// <summary>Data/hora inicial em UTC (inclusive).</summary>
    public DateTime? Inicio { get; set; }

    /// <summary>Data/hora final em UTC (exclusive).</summary>
    public DateTime? Fim { get; set; }
}
