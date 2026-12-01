namespace EsgAgua.Api.Models;

/// <summary>
/// Região geográfica dos imóveis. Latitude e longitude são usadas para consultar
/// a chuva do período na API Open-Meteo (relatório por região).
/// </summary>
public class Regiao
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public ICollection<Imovel> Imoveis { get; set; } = new List<Imovel>();
}
