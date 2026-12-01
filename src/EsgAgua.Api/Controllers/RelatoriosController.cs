using EsgAgua.Api.Services.Relatorios;
using EsgAgua.Api.ViewModels.Relatorios;
using EsgAgua.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsgAgua.Api.Controllers;

[ApiController]
[Route("api/relatorios")]
[Authorize(Roles = Perfis.Admin)] // Relatório da região inteira: só o Admin.
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
public class RelatoriosController : ControllerBase
{
    private readonly IRelatorioService _service;

    public RelatoriosController(IRelatorioService service)
    {
        _service = service;
    }

    /// <summary>
    /// Relatório de impacto hídrico da região no período: consumo x limites x chuva (Open-Meteo),
    /// risco hídrico e plano de mitigação.
    /// </summary>
    [HttpGet("regioes/{regiaoId:int}")]
    [ProducesResponseType(typeof(RelatorioRegiaoViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RelatorioRegiaoViewModel>> PorRegiao(
        int regiaoId, [FromQuery] PeriodoQuery periodo, CancellationToken ct)
    {
        // O período já chega validado pelo ValidacaoFilter (PeriodoQueryValidator).
        var relatorio = await _service.GerarPorRegiaoAsync(regiaoId, periodo.Inicio!.Value, periodo.Fim!.Value, ct);
        if (relatorio is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Região não encontrada");
        }

        return Ok(relatorio);
    }
}
