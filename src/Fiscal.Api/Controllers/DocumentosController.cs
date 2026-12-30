using System.Net.Mime;
using Fiscal.Aplicacao;
using Fiscal.Aplicacao.Documentos;
using Microsoft.AspNetCore.Mvc;

namespace Fiscal.Api.Controllers;

[ApiController]
[Route("api/documentos")]
[Produces(MediaTypeNames.Application.Json)]
[ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public class DocumentosController(ServicoDocumentos servico, ILogger<DocumentosController> logger) : ControllerBase
{
    private const int TamanhoMaximoArquivo = 5 * 1024 * 1024;

    /// <summary>Recebe o XML de uma NFe, um CTe ou uma NFSe.</summary>
    /// <remarks>Reenviar o mesmo arquivo devolve o documento já gravado, com status 200.</remarks>
    [HttpPost]
    [Consumes(MediaTypeNames.Multipart.FormData)]
    [RequestSizeLimit(TamanhoMaximoArquivo)]
    [ProducesResponseType<DetalheDocumento>(StatusCodes.Status201Created)]
    [ProducesResponseType<DetalheDocumento>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Receber(IFormFile arquivo, CancellationToken ct)
    {
        using var memoria = new MemoryStream();
        await arquivo.CopyToAsync(memoria, ct);

        var (documento, criado) = await servico.ReceberAsync(memoria.ToArray(), ct);

        logger.LogInformation("{Tipo} {Id} recebido (novo: {Criado})", documento.Tipo, documento.Id, criado);

        return criado
            ? CreatedAtAction(nameof(Obter), new { id = documento.Id }, documento)
            : Ok(documento);
    }

    /// <summary>Lista os documentos, do mais recente para o mais antigo.</summary>
    [HttpGet]
    [ProducesResponseType<Pagina<ItemDocumento>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Listar([FromQuery] FiltroDocumentos filtro, CancellationToken ct) =>
        Ok(await servico.ListarAsync(filtro, ct));

    /// <summary>Consulta os detalhes de um documento.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<DetalheDocumento>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(Guid id, CancellationToken ct)
    {
        var documento = await servico.ObterAsync(id, ct);
        return documento is null ? NotFound() : Ok(documento);
    }

    /// <summary>Baixa o XML original, sem mascaramento.</summary>
    [HttpGet("{id:guid}/xml")]
    [Produces(MediaTypeNames.Application.Xml)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> BaixarXml(Guid id, CancellationToken ct)
    {
        var xml = await servico.ObterXmlAsync(id, ct);
        if (xml is null)
            return NotFound();

        logger.LogInformation("XML do documento {Id} baixado", id);
        return File(xml, MediaTypeNames.Application.Xml, $"{id}.xml");
    }

    /// <summary>Atualiza a situação e a observação.</summary>
    /// <remarks>Os dados fiscais não mudam, pois precisam continuar iguais ao XML assinado.</remarks>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<DetalheDocumento>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(Guid id, AtualizacaoDocumento dados, CancellationToken ct)
    {
        var documento = await servico.AtualizarAsync(id, dados, ct);
        return documento is null ? NotFound() : Ok(documento);
    }

    /// <summary>Exclui um documento. O registro continua no banco, mas some das consultas.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct) =>
        await servico.ExcluirAsync(id, ct) ? NoContent() : NotFound();
}
