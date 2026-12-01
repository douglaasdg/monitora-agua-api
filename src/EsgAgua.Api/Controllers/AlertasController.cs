using EsgAgua.Api.Services.Alertas;
using EsgAgua.Api.ViewModels.Alertas;
using EsgAgua.Api.ViewModels.Comum;
using EsgAgua.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsgAgua.Api.Controllers;

[ApiController]
[Route("api/alertas")]
[Authorize] // Admin e Morador; o Morador só enxerga alertas dos próprios imóveis.
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class AlertasController : ControllerBase
{
    private readonly IAlertaService _service;

    public AlertasController(IAlertaService service)
    {
        _service = service;
    }

    /// <summary>Lista alertas com paginação e filtros (resolvido, imóvel, tipo).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginaViewModel<AlertaViewModel>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaViewModel<AlertaViewModel>>> Listar(
        [FromQuery] FiltroAlertasQuery filtro, CancellationToken ct)
    {
        return Ok(await _service.ListarAsync(filtro, ct));
    }

    /// <summary>Marca o alerta como resolvido. Somente Admin.</summary>
    [HttpPatch("{id:long}/resolver")]
    [Authorize(Roles = Perfis.Admin)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(AlertaViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AlertaViewModel>> Resolver(long id, CancellationToken ct)
    {
        var (resultado, alerta) = await _service.ResolverAsync(id, ct);

        return resultado switch
        {
            ResultadoResolucao.NaoEncontrado => Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Alerta não encontrado"),
            ResultadoResolucao.JaResolvido => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Alerta já resolvido", detail: $"O alerta {id} já tinha sido resolvido."),
            _ => Ok(alerta)
        };
    }
}
