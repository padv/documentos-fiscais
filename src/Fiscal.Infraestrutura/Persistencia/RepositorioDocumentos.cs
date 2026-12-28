using System.Text.Json;
using Fiscal.Aplicacao;
using Fiscal.Aplicacao.Documentos;
using Fiscal.Aplicacao.Eventos;
using Fiscal.Dominio.Documentos;
using Fiscal.Infraestrutura.Seguranca;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fiscal.Infraestrutura.Persistencia;

public class RepositorioDocumentos(FiscalContexto contexto, ProtetorDados protetor) : IRepositorioDocumentos
{
    private const int ErroIndiceUnico = 2067; // SQLITE_CONSTRAINT_UNIQUE

    public Task<DocumentoFiscal?> ObterAsync(Guid id, CancellationToken ct) =>
        contexto.Documentos.FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<DocumentoFiscal?> ObterPorChaveAsync(ChaveAcesso chave, CancellationToken ct)
    {
        var hash = protetor.Hash(chave.Valor);

        return contexto.Documentos
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => EF.Property<string>(d, FiscalContexto.ChaveHash) == hash, ct);
    }

    public async Task<Pagina<ItemDocumento>> ListarAsync(FiltroDocumentos filtro, CancellationToken ct)
    {
        var consulta = AplicarFiltros(contexto.Documentos.AsNoTracking(), filtro);
        var total = await consulta.CountAsync(ct);

        // A projeção evita carregar e descriptografar o XML de cada documento da página.
        var itens = await consulta
            .OrderByDescending(d => d.DataEmissao)
            .ThenByDescending(d => d.Id)
            .Skip((filtro.Pagina - 1) * filtro.Tamanho)
            .Take(filtro.Tamanho)
            .Select(d => new ItemDocumento(
                d.Id,
                d.Tipo,
                d.Numero,
                d.DataEmissao,
                d.Emitente.Documento!.Mascarado,
                d.Emitente.Nome,
                d.Emitente.Uf,
                d.ValorTotal,
                d.Situacao))
            .ToListAsync(ct);

        return new Pagina<ItemDocumento>(itens, filtro.Pagina, filtro.Tamanho, total);
    }

    public async Task<bool> TentarInserirAsync(DocumentoFiscal documento, EventoDocumento evento, CancellationToken ct)
    {
        var entrada = contexto.Documentos.Add(documento);
        entrada.Property(FiscalContexto.ChaveHash).CurrentValue = protetor.Hash(documento.Chave.Valor);
        entrada.Property(FiscalContexto.EmitenteHash).CurrentValue = protetor.Hash(documento.Emitente.Documento!.Valor);
        AdicionarNoOutbox(evento);

        try
        {
            await contexto.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: ErroIndiceUnico })
        {
            contexto.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task SalvarAsync(EventoDocumento? evento, CancellationToken ct)
    {
        if (evento is not null)
            AdicionarNoOutbox(evento);

        try
        {
            // Documento e evento vão na mesma transação.
            await contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflitoException("O documento foi alterado por outra pessoa. Consulte novamente antes de salvar.");
        }
    }

    private void AdicionarNoOutbox(EventoDocumento evento) => contexto.Outbox.Add(new MensagemOutbox
    {
        Id = evento.Id,
        Tipo = evento.Tipo,
        Conteudo = JsonSerializer.Serialize(evento),
        CriadaEm = evento.OcorridoEm
    });

    private IQueryable<DocumentoFiscal> AplicarFiltros(IQueryable<DocumentoFiscal> consulta, FiltroDocumentos filtro)
    {
        if (!string.IsNullOrWhiteSpace(filtro.CnpjEmitente))
        {
            var hash = protetor.Hash(CpfCnpj.Criar(filtro.CnpjEmitente).Valor);
            consulta = consulta.Where(d => EF.Property<string>(d, FiscalContexto.EmitenteHash) == hash);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Uf))
        {
            var uf = filtro.Uf.ToUpperInvariant();
            consulta = consulta.Where(d => d.Emitente.Uf == uf);
        }

        if (filtro.Tipo is { } tipo)
            consulta = consulta.Where(d => d.Tipo == tipo);

        if (filtro.DataInicial is { } inicial)
        {
            var inicio = inicial.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(d => d.DataEmissao >= inicio);
        }

        // "Menor que o dia seguinte" inclui o último dia inteiro.
        if (filtro.DataFinal is { } final && final < DateOnly.MaxValue)
        {
            var fim = final.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(d => d.DataEmissao < fim);
        }

        return consulta;
    }
}
