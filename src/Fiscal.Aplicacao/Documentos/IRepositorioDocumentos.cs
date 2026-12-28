using Fiscal.Aplicacao.Eventos;
using Fiscal.Dominio.Documentos;

namespace Fiscal.Aplicacao.Documentos;

public interface IRepositorioDocumentos
{
    Task<DocumentoFiscal?> ObterAsync(Guid id, CancellationToken ct);

    /// <summary>Também encontra documentos excluídos, para que um reenvio não crie duplicata.</summary>
    Task<DocumentoFiscal?> ObterPorChaveAsync(ChaveAcesso chave, CancellationToken ct);

    Task<Pagina<ItemDocumento>> ListarAsync(FiltroDocumentos filtro, CancellationToken ct);

    /// <summary>Retorna falso se outra requisição já gravou a mesma chave.</summary>
    Task<bool> TentarInserirAsync(DocumentoFiscal documento, EventoDocumento evento, CancellationToken ct);

    Task SalvarAsync(EventoDocumento? evento, CancellationToken ct);
}
