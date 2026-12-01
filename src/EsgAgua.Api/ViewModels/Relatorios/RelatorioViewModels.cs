namespace EsgAgua.Api.ViewModels.Relatorios;

/// <summary>
/// Período do relatório, em dias de Brasília (?inicio=2026-11-01&amp;fim=2026-11-30).
/// Regras em ViewModels/Validadores/PeriodoQueryValidator.
/// </summary>
public class PeriodoQuery
{
    public const int MaximoDias = 366;

    public DateOnly? Inicio { get; set; }
    public DateOnly? Fim { get; set; }
}

public class RelatorioRegiaoViewModel
{
    public int RegiaoId { get; init; }
    public string Regiao { get; init; } = string.Empty;
    public DateOnly Inicio { get; init; }
    public DateOnly Fim { get; init; }
    public int Dias { get; init; }

    public double ConsumoTotalLitros { get; init; }
    public double LimiteTotalLitros { get; init; }

    /// <summary>Consumo total do período em relação ao limite somado de todos os imóveis.</summary>
    public double PercentualDoLimite { get; init; }

    public int AlertasVazamento { get; init; }
    public int AlertasDesperdicio { get; init; }
    public int VazamentosPendentes { get; init; }

    public ChuvaViewModel Chuva { get; init; } = new();

    /// <summary>Baixo, Moderado ou Alto: cruza consumo x limite x chuva.</summary>
    public string RiscoHidrico { get; init; } = string.Empty;

    public IReadOnlyList<ConsumoImovelViewModel> Imoveis { get; init; } = Array.Empty<ConsumoImovelViewModel>();
    public IReadOnlyList<string> PlanoDeMitigacao { get; init; } = Array.Empty<string>();
}

public class ConsumoImovelViewModel
{
    public int ImovelId { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public double ConsumoTotalLitros { get; init; }
    public double MediaDiariaLitros { get; init; }
    public double LimiteDiarioLitros { get; init; }
    public double PercentualDoLimite { get; init; }
    public int AlertasVazamento { get; init; }
    public int AlertasDesperdicio { get; init; }
}

/// <summary>Dados de chuva da Open-Meteo. Se a API externa falhar, Disponivel = false e o relatório sai mesmo assim.</summary>
public class ChuvaViewModel
{
    public bool Disponivel { get; init; }
    public string Fonte { get; init; } = "Open-Meteo (archive-api.open-meteo.com)";
    public double? TotalMm { get; init; }
    public double? MediaDiariaMm { get; init; }
    public int? DiasComDados { get; init; }
    public int? DiasSemChuva { get; init; }
    public string? Aviso { get; init; }
}
