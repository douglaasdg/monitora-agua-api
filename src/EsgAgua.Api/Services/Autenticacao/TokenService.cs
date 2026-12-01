using System.Text;
using EsgAgua.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EsgAgua.Api.Services.Autenticacao;

/// <summary>Nomes curtos das claims gravadas no token (aparecem assim no jwt.io).</summary>
public static class ClaimsToken
{
    public const string Id = "sub";
    public const string Nome = "name";
    public const string Email = "email";
    public const string Perfil = "role";
    public const string IdDoToken = "jti";
}

public interface ITokenService
{
    (string Token, DateTime ExpiraEm) GerarToken(Usuario usuario);
}

/// <summary>Gera o JWT assinado com HMAC-SHA256 contendo id, nome, e-mail e perfil do usuário.</summary>
public class TokenService : ITokenService
{
    private readonly JwtOptions _options;

    public TokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public (string Token, DateTime ExpiraEm) GerarToken(Usuario usuario)
    {
        var agora = DateTime.UtcNow;
        var expiraEm = agora.AddMinutes(_options.ExpiracaoMinutos);

        var descritor = new SecurityTokenDescriptor
        {
            Issuer = _options.Emissor,
            Audience = _options.Audiencia,
            IssuedAt = agora,
            NotBefore = agora,
            Expires = expiraEm,
            Claims = new Dictionary<string, object>
            {
                [ClaimsToken.Id] = usuario.Id.ToString(),
                [ClaimsToken.Nome] = usuario.Nome,
                [ClaimsToken.Email] = usuario.Email,
                [ClaimsToken.Perfil] = usuario.Perfil.ToString(),
                [ClaimsToken.IdDoToken] = Guid.NewGuid().ToString()
            },
            SigningCredentials = new SigningCredentials(CriarChave(_options.Chave), SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descritor), expiraEm);
    }

    public static SymmetricSecurityKey CriarChave(string chave) => new(Encoding.UTF8.GetBytes(chave));
}
