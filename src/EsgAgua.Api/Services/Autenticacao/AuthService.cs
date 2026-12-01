using EsgAgua.Api.Data;
using EsgAgua.Api.Models;
using EsgAgua.Api.ViewModels.Autenticacao;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EsgAgua.Api.Services.Autenticacao;

public interface IAuthService
{
    /// <summary>Retorna null quando e-mail ou senha não conferem (sem dizer qual dos dois).</summary>
    Task<LoginRespostaViewModel?> LoginAsync(LoginViewModel dados, CancellationToken ct);
}

public class AuthService : IAuthService
{
    private readonly EsgAguaDbContext _db;
    private readonly ITokenService _tokenService;
    private readonly IPasswordHasher<Usuario> _passwordHasher;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        EsgAguaDbContext db,
        ITokenService tokenService,
        IPasswordHasher<Usuario> passwordHasher,
        ILogger<AuthService> logger)
    {
        _db = db;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task<LoginRespostaViewModel?> LoginAsync(LoginViewModel dados, CancellationToken ct)
    {
        var email = dados.Email.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        // Mesmo sem usuário, verifica a senha contra um hash qualquer: assim a resposta demora o mesmo
        // tempo nos dois casos e ninguém descobre quais e-mails existem medindo o tempo.
        var hash = usuario?.SenhaHash ?? HashParaUsuarioInexistente;
        var resultado = _passwordHasher.VerifyHashedPassword(usuario ?? new Usuario(), hash, dados.Senha);

        if (usuario is null || resultado == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Login recusado para {Email}", email);
            return null;
        }

        var (token, expiraEm) = _tokenService.GerarToken(usuario);
        _logger.LogInformation("Login do usuário {UsuarioId} ({Perfil})", usuario.Id, usuario.Perfil);

        return new LoginRespostaViewModel
        {
            Token = token,
            ExpiraEm = expiraEm,
            Usuario = new UsuarioLogadoViewModel
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Perfil = usuario.Perfil.ToString()
            }
        };
    }

    // Hash válido de uma senha aleatória, só para igualar o tempo de resposta.
    private const string HashParaUsuarioInexistente =
        "AQAAAAIAAYagAAAAEEJ9zC7qiXSyQHloWBbSeZjoalzu0/hXeWDIcJxQPcCaHWCOK6qfkrtjwvmHtD7shw==";
}
