namespace EsgAgua.Api.Models;

/// <summary>Residência ou empresa monitorada por um sensor de água.</summary>
public class Imovel
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public TipoImovel Tipo { get; set; }

    /// <summary>Consumo máximo esperado por dia. Passou disso, gera alerta de desperdício.</summary>
    public double LimiteDiarioLitros { get; set; }

    public int RegiaoId { get; set; }
    public Regiao? Regiao { get; set; }

    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public ICollection<Leitura> Leituras { get; set; } = new List<Leitura>();
    public ICollection<Alerta> Alertas { get; set; } = new List<Alerta>();
}
