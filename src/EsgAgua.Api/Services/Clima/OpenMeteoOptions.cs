namespace EsgAgua.Api.Services.Clima;

/// <summary>Configuração da seção "OpenMeteo" do appsettings.json.</summary>
public class OpenMeteoOptions
{
    public const string Secao = "OpenMeteo";

    public string BaseUrl { get; set; } = "https://archive-api.open-meteo.com/";
    public int TimeoutSegundos { get; set; } = 5;
    public int CacheHoras { get; set; } = 6;
}
