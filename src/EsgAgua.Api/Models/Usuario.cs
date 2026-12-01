namespace EsgAgua.Api.Models;

/// <summary>Usuário do sistema. Admin vê tudo; Morador vê só os próprios imóveis.</summary>
public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    /// <summary>Hash da senha (PasswordHasher do ASP.NET Core Identity). A senha em texto nunca é salva.</summary>
    public string SenhaHash { get; set; } = string.Empty;

    public PerfilUsuario Perfil { get; set; }

    public ICollection<Imovel> Imoveis { get; set; } = new List<Imovel>();
}
