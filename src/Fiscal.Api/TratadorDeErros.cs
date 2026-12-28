using Fiscal.Aplicacao;
using Fiscal.Dominio;
using Microsoft.AspNetCore.Diagnostics;

namespace Fiscal.Api;

public class TratadorDeErros(IProblemDetailsService problemas, ILogger<TratadorDeErros> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception erro, CancellationToken ct)
    {
        var (status, mensagem) = erro switch
        {
            RegraDeNegocioException => (StatusCodes.Status422UnprocessableEntity, erro.Message),
            ConflitoException => (StatusCodes.Status409Conflict, erro.Message),
            BadHttpRequestException requisicao => (requisicao.StatusCode, "Requisição inválida."),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno. Tente novamente mais tarde.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(erro, "Erro não tratado em {Metodo} {Caminho}", contexto.Request.Method, contexto.Request.Path);

        contexto.Response.StatusCode = status;

        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = contexto,
            ProblemDetails = { Status = status, Detail = mensagem }
        });
    }
}
