using EsgAgua.Api.Infraestrutura;
using EsgAgua.Api.Services.Autenticacao;
using EsgAgua.Api.ViewModels.Autenticacao;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EsgAgua.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IAuthService _service;

    public AuthController(IAuthService service)
    {
        _service = service;
    }

    /// <summary>
    /// Troca e-mail e senha por um token JWT. Use o token no header
    /// "Authorization: Bearer {token}" (no Swagger: botão Authorize).
    /// Limite de tentativas por minuto para dificultar ataque de força bruta.
    /// </summary>
    [HttpPost("login")]
    [EnableRateLimiting(ConfiguracaoSeguranca.PoliticaLogin)]
    [ProducesResponseType(typeof(LoginRespostaViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginRespostaViewModel>> Login([FromBody] LoginViewModel dados, CancellationToken ct)
    {
        var resposta = await _service.LoginAsync(dados, ct);
        if (resposta is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Credenciais inválidas",
                detail: "E-mail ou senha incorretos.");
        }

        return Ok(resposta);
    }
}
