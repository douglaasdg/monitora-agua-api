using System.Security.Claims;
using EsgAgua.Api.Models;
using EsgAgua.Api.Services.Autenticacao;

namespace EsgAgua.Api.Services.Comum;

/// <summary>Quem está fazendo a requisição, lido do token JWT.</summary>
public interface IUsuarioAtual
{
    /// <summary>
    /// Id para filtrar os dados: o id do Morador logado (só vê os próprios imóveis)
    /// ou null para o Admin (vê tudo).
    /// </summary>
    int? UsuarioIdFiltro { get; }
}

/// <summary>
/// Lê as claims do token JWT. Os endpoints de negócio exigem login ([Authorize]),
/// então sempre há um usuário aqui: Admin → null (sem filtro), Morador → o próprio id.
/// </summary>
public class UsuarioAtual : IUsuarioAtual
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UsuarioAtual(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? UsuarioIdFiltro
    {
        get
        {
            var usuario = _httpContextAccessor.HttpContext?.User;
            // Nega por padrão: só o Admin autenticado fica sem filtro. Sem login ou com token
            // sem id válido, usa um id que não existe (não enxerga nada).
            const int SemAcesso = -1;
            if (usuario?.Identity?.IsAuthenticated != true)
            {
                return SemAcesso;
            }
            if (usuario.IsInRole(Perfis.Admin))
            {
                return null;
            }

            var id = usuario.FindFirstValue(ClaimsToken.Id);
            return int.TryParse(id, out var usuarioId) ? usuarioId : SemAcesso;
        }
    }
}
