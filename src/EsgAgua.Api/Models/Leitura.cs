namespace EsgAgua.Api.Models;

/// <summary>Medição enviada pelo sensor do imóvel. É a tabela que mais cresce.</summary>
public class Leitura
{
    public long Id { get; set; }

    public int ImovelId { get; set; }
    public Imovel? Imovel { get; set; }

    /// <summary>Momento da medição, sempre em UTC.</summary>
    public DateTime DataHora { get; set; }

    /// <summary>Volume consumido desde a leitura anterior.</summary>
    public double VolumeLitros { get; set; }

    /// <summary>Vazão instantânea. Vazão &gt; 0 de madrugada indica possível vazamento.</summary>
    public double VazaoLitrosMin { get; set; }
}
