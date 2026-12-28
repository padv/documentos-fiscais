using Fiscal.Aplicacao.Eventos;
using Fiscal.Dominio.Documentos;

namespace Fiscal.Aplicacao.Documentos;

public class ServicoDocumentos(ILeitorXmlFiscal leitor, IRepositorioDocumentos repositorio, TimeProvider relogio)
{
    private DateTime Agora => relogio.GetUtcNow().UtcDateTime;

    public async Task<(DetalheDocumento Documento, bool Criado)> ReceberAsync(byte[] conteudo, CancellationToken ct)
    {
        var lido = leitor.Ler(conteudo);
        var existente = await repositorio.ObterPorChaveAsync(lido.Dados.Chave, ct);

        if (existente is null)
        {
            var novo = new DocumentoFiscal(lido.Dados, conteudo, lido.Hash, Agora);
            var evento = EventoDocumento.Criar(EventoDocumento.Processado, novo.Id, Agora);

            if (await repositorio.TentarInserirAsync(novo, evento, ct))
                return (DetalheDocumento.De(novo), true);

            // Duas requisições com o mesmo XML chegaram juntas e a outra gravou primeiro.
            existente = await repositorio.ObterPorChaveAsync(lido.Dados.Chave, ct)
                ?? throw new ConflitoException("O documento está sendo processado. Tente novamente.");
        }

        if (existente.HashXml != lido.Hash)
            throw new ConflitoException("Já existe um documento com esta chave de acesso e conteúdo diferente.");

        if (existente.Excluido)
        {
            existente.Restaurar(Agora);
            await repositorio.SalvarAsync(
                EventoDocumento.Criar(EventoDocumento.Processado, existente.Id, Agora), ct);
        }

        return (DetalheDocumento.De(existente), false);
    }

    public Task<Pagina<ItemDocumento>> ListarAsync(FiltroDocumentos filtro, CancellationToken ct) =>
        repositorio.ListarAsync(filtro, ct);

    public async Task<DetalheDocumento?> ObterAsync(Guid id, CancellationToken ct)
    {
        var documento = await repositorio.ObterAsync(id, ct);
        return documento is null ? null : DetalheDocumento.De(documento);
    }

    public async Task<byte[]?> ObterXmlAsync(Guid id, CancellationToken ct) =>
        (await repositorio.ObterAsync(id, ct))?.Xml;

    public async Task<DetalheDocumento?> AtualizarAsync(Guid id, AtualizacaoDocumento dados, CancellationToken ct)
    {
        var documento = await repositorio.ObterAsync(id, ct);
        if (documento is null)
            return null;

        if (documento.Versao != dados.Versao)
            throw new ConflitoException("O documento foi alterado por outra pessoa. Consulte novamente antes de salvar.");

        documento.Atualizar(dados.Situacao!.Value, dados.Observacao, Agora);
        await repositorio.SalvarAsync(null, ct);

        return DetalheDocumento.De(documento);
    }

    public async Task<bool> ExcluirAsync(Guid id, CancellationToken ct)
    {
        var documento = await repositorio.ObterAsync(id, ct);
        if (documento is null)
            return false;

        documento.Excluir(Agora);
        await repositorio.SalvarAsync(EventoDocumento.Criar(EventoDocumento.Excluido, id, Agora), ct);

        return true;
    }
}
