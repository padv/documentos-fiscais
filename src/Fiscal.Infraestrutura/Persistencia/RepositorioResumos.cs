using Fiscal.Aplicacao.Resumos;
using Fiscal.Dominio.Resumos;
using Fiscal.Infraestrutura.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace Fiscal.Infraestrutura.Persistencia;

public class RepositorioResumos(FiscalContexto contexto, ProtetorDados protetor, TimeProvider relogio)
    : IRepositorioResumos
{
    public async Task RecalcularAsync(Guid documentoId, CancellationToken ct)
    {
        // No SQLite a transação já começa reservando a escrita, então dois consumidores
        // não calculam o mesmo resumo ao mesmo tempo.
        await using var transacao = await contexto.Database.BeginTransactionAsync(ct);

        // O documento pode ter sido excluído, e o resumo precisa refletir isso.
        var documento = await contexto.Documentos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(d => d.Id == documentoId)
            .Select(d => new { d.DataEmissao, d.Emitente.Documento, d.Emitente.Nome })
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException($"Documento {documentoId} não encontrado.");

        var emitente = documento.Documento!;
        var hash = protetor.Hash(emitente.Valor);
        var inicio = new DateTime(documento.DataEmissao.Year, documento.DataEmissao.Month, 1);
        var fim = inicio.AddMonths(1);

        // O SQLite não soma decimal, por isso a soma é feita na aplicação.
        var valores = await contexto.Documentos
            .Where(d => EF.Property<string>(d, FiscalContexto.EmitenteHash) == hash
                && d.DataEmissao >= inicio
                && d.DataEmissao < fim)
            .Select(d => d.ValorTotal)
            .ToListAsync(ct);

        var resumo = await contexto.Resumos.FirstOrDefaultAsync(r =>
            r.Ano == inicio.Year
            && r.Mes == inicio.Month
            && EF.Property<string>(r, FiscalContexto.EmitenteHash) == hash, ct);

        if (resumo is null)
        {
            resumo = new ResumoMensal(emitente, inicio.Year, inicio.Month);
            contexto.Resumos.Add(resumo).Property(FiscalContexto.EmitenteHash).CurrentValue = hash;
        }

        resumo.Atualizar(documento.Nome, valores, relogio.GetUtcNow().UtcDateTime);

        await contexto.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<ItemResumo>> ListarAsync(int ano, int mes, CancellationToken ct)
    {
        var resumos = await contexto.Resumos
            .AsNoTracking()
            .Where(r => r.Ano == ano && r.Mes == mes && r.Quantidade > 0)
            .ToListAsync(ct);

        return resumos
            .OrderByDescending(r => r.ValorTotal)
            .Select(r => new ItemResumo(
                r.Emitente.Mascarado, r.NomeEmitente, r.Ano, r.Mes, r.Quantidade, r.ValorTotal, r.AtualizadoEm))
            .ToList();
    }
}
