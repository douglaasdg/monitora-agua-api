namespace EsgAgua.Api.Services.Comum;

/// <summary>
/// O banco guarda tudo em UTC, mas as regras de negócio ("madrugada", "consumo do dia")
/// dependem do horário de Brasília. O Brasil não tem horário de verão desde 2019,
/// então Brasília é sempre UTC-3.
/// </summary>
public static class FusoHorario
{
    public static readonly TimeSpan OffsetBrasilia = TimeSpan.FromHours(-3);

    public static DateTime ParaHorarioBrasilia(DateTime utc) => utc + OffsetBrasilia;

    /// <summary>Meia-noite de Brasília do dia informado, convertida para UTC (03:00 UTC).</summary>
    public static DateTime InicioDoDiaUtc(DateOnly dia) =>
        dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - OffsetBrasilia;

    public static DateOnly HojeEmBrasilia() => DateOnly.FromDateTime(ParaHorarioBrasilia(DateTime.UtcNow));

    /// <summary>Datas sem fuso (Kind Unspecified) são tratadas como UTC.</summary>
    public static DateTime NormalizarParaUtc(DateTime data) => data.Kind switch
    {
        DateTimeKind.Local => data.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(data, DateTimeKind.Utc),
        _ => data
    };

    /// <summary>O EF devolve DateTime com Kind Unspecified; marca como UTC para o JSON sair com "Z".</summary>
    public static DateTime ComoUtc(DateTime data) => DateTime.SpecifyKind(data, DateTimeKind.Utc);
}
