namespace EsgAgua.Api.Services.Autenticacao;

/// <summary>
/// Seção "Jwt" da configuração. A Chave nunca fica no appsettings.json:
/// em desenvolvimento está no appsettings.Development.json e no Docker vem de Jwt__Chave.
/// </summary>
public class JwtOptions
{
    public const string Secao = "Jwt";

    /// <summary>HMAC-SHA256 exige pelo menos 256 bits (32 bytes) de chave.</summary>
    public const int TamanhoMinimoChaveBytes = 32;

    public string Emissor { get; set; } = "EsgAgua.Api";
    public string Audiencia { get; set; } = "EsgAgua.Clientes";
    public int ExpiracaoMinutos { get; set; } = 60;
    public string Chave { get; set; } = string.Empty;
}
