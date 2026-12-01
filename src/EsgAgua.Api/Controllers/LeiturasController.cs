using EsgAgua.Api.Services.Leituras;
using EsgAgua.Api.ViewModels.Comum;
using EsgAgua.Api.ViewModels.Leituras;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsgAgua.Api.Controllers;

/// <summary>
/// Controller fino: recebe o ViewModel, chama o Service e traduz o resultado em status HTTP.
/// Nenhuma regra de negócio fica aqui.
/// </summary>
[ApiController]
[Route("api/leituras")]
[Authorize] // Admin e Morador; o Morador só enxerga e registra leituras dos próprios imóveis.
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public class LeiturasController : ControllerBase
{
    private readonly ILeituraService _service;

    public LeiturasController(ILeituraService service)
    {
        _service = service;
    }

    /// <summary>Registra a leitura do sensor e dispara alertas de vazamento ou desperdício.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(RegistroLeituraResultadoViewModel), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RegistroLeituraResultadoViewModel>> Registrar(
        [FromBody] RegistrarLeituraViewModel dados, CancellationToken ct)
    {
        var resultado = await _service.RegistrarAsync(dados, ct);
        if (resultado is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Imóvel não encontrado",
                detail: $"Não existe imóvel {dados.ImovelId} acessível para este usuário.");
        }

        return CreatedAtAction(nameof(ObterPorId), new { id = resultado.Leitura.Id }, resultado);
    }

    /// <summary>Lista leituras com paginação, das mais recentes para as mais antigas.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginaViewModel<LeituraViewModel>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginaViewModel<LeituraViewModel>>> Listar(
        [FromQuery] FiltroLeiturasQuery filtro, CancellationToken ct)
    {
        return Ok(await _service.ListarAsync(filtro, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(LeituraViewModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeituraViewModel>> ObterPorId(long id, CancellationToken ct)
    {
        var leitura = await _service.ObterPorIdAsync(id, ct);
        if (leitura is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Leitura não encontrada");
        }

        return Ok(leitura);
    }
}
