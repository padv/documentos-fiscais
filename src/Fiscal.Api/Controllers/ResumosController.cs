using System.ComponentModel.DataAnnotations;
using System.Net.Mime;
using Fiscal.Aplicacao.Resumos;
using Microsoft.AspNetCore.Mvc;

namespace Fiscal.Api.Controllers;

[ApiController]
[Route("api/resumos")]
[Produces(MediaTypeNames.Application.Json)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public class ResumosController(IRepositorioResumos resumos) : ControllerBase
{
    /// <summary>Total de documentos por emitente no mês. É atualizado pelo Worker, em segundo plano.</summary>
    [HttpGet("{ano:int}/{mes:int}")]
    [ProducesResponseType<IReadOnlyList<ItemResumo>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(int ano, [Range(1, 12)] int mes, CancellationToken ct) =>
        Ok(await resumos.ListarAsync(ano, mes, ct));
}
