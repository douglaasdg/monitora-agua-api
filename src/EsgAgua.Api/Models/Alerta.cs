namespace EsgAgua.Api.Models;

/// <summary>Alerta gerado automaticamente a partir de uma leitura (vazamento ou desperdício).</summary>
public class Alerta
{
    public long Id { get; set; }

    public int ImovelId { get; set; }
    public Imovel? Imovel { get; set; }

    /// <summary>Leitura que disparou o alerta.</summary>
    public long LeituraId { get; set; }
    public Leitura? Leitura { get; set; }

    public TipoAlerta Tipo { get; set; }
    public SeveridadeAlerta Severidade { get; set; }
    public string Mensagem { get; set; } = string.Empty;

    /// <summary>Momento em que o alerta foi gerado, em UTC.</summary>
    public DateTime DataHora { get; set; }

    public bool Resolvido { get; set; }

    /// <summary>Preenchido pelo PATCH /api/alertas/{id}/resolver.</summary>
    public DateTime? ResolvidoEm { get; set; }
}
