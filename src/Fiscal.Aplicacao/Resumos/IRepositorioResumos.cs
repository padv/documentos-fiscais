namespace Fiscal.Aplicacao.Resumos;

public interface IRepositorioResumos
{
    /// <summary>
    /// Refaz o resumo do emitente no mês do documento informado. Como parte sempre dos documentos gravados,
    /// executar duas vezes para o mesmo evento dá o mesmo resultado.
    /// </summary>
    Task RecalcularAsync(Guid documentoId, CancellationToken ct);

    Task<IReadOnlyList<ItemResumo>> ListarAsync(int ano, int mes, CancellationToken ct);
}

public sealed record ItemResumo(
    string EmitenteDocumento,
    string? EmitenteNome,
    int Ano,
    int Mes,
    int Quantidade,
    decimal ValorTotal,
    DateTime AtualizadoEm);
