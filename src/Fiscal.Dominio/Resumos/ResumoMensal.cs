using Fiscal.Dominio.Documentos;

namespace Fiscal.Dominio.Resumos;

public class ResumoMensal
{
    // Usado pelo EF Core.
    private ResumoMensal() { }

    public ResumoMensal(CpfCnpj emitente, int ano, int mes)
    {
        Id = Guid.CreateVersion7();
        Emitente = emitente;
        Ano = ano;
        Mes = mes;
    }

    public Guid Id { get; private set; }
    public CpfCnpj Emitente { get; private set; } = null!;
    public string? NomeEmitente { get; private set; }
    public int Ano { get; private set; }
    public int Mes { get; private set; }
    public int Quantidade { get; private set; }
    public decimal ValorTotal { get; private set; }
    public DateTime AtualizadoEm { get; private set; }

    public void Atualizar(string? nomeEmitente, IReadOnlyCollection<decimal> valores, DateTime agora)
    {
        NomeEmitente = nomeEmitente;
        Quantidade = valores.Count;
        ValorTotal = valores.Sum();
        AtualizadoEm = agora;
    }
}
