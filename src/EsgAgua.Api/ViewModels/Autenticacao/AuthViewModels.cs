namespace EsgAgua.Api.ViewModels.Autenticacao;

/// <summary>Corpo do POST /api/auth/login.</summary>
public class LoginViewModel
{
    public string Email { get; set; } = string.Empty;
    public string Senha { get; set; } = string.Empty;
}

/// <summary>Token para usar no header: Authorization: Bearer {token}.</summary>
public class LoginRespostaViewModel
{
    public string Token { get; init; } = string.Empty;
    public string Tipo { get; init; } = "Bearer";
    public DateTime ExpiraEm { get; init; }
    public UsuarioLogadoViewModel Usuario { get; init; } = new();
}

public class UsuarioLogadoViewModel
{
    public int Id { get; init; }
    public string Nome { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Perfil { get; init; } = string.Empty;
}
