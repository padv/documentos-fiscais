using Fiscal.Dominio.Documentos;

namespace Fiscal.Aplicacao.Documentos;

public sealed record ItemDocumento(
    Guid Id,
    TipoDocumento Tipo,
    string Numero,
    DateTime DataEmissao,
    string EmitenteDocumento,
    string? EmitenteNome,
    string? EmitenteUf,
    decimal ValorTotal,
    SituacaoDocumento Situacao);

public sealed record DetalheParticipante(string? Documento, string? Nome, string? Uf)
{
    public static DetalheParticipante? De(Participante? participante) => participante is null
        ? null
        : new(participante.Documento?.Mascarado, participante.Nome, participante.Uf);
}

public sealed record DetalheDocumento(
    Guid Id,
    TipoDocumento Tipo,
    string Chave,
    string Numero,
    string? Serie,
    DateTime DataEmissao,
    DetalheParticipante Emitente,
    DetalheParticipante? Destinatario,
    decimal ValorTotal,
    SituacaoDocumento Situacao,
    string? Observacao,
    DateTime RecebidoEm,
    DateTime? AtualizadoEm,
    int Versao)
{
    public static DetalheDocumento De(DocumentoFiscal d) => new(
        d.Id,
        d.Tipo,
        d.Chave.ToString(),
        d.Numero,
        d.Serie,
        d.DataEmissao,
        DetalheParticipante.De(d.Emitente)!,
        DetalheParticipante.De(d.Destinatario),
        d.ValorTotal,
        d.Situacao,
        d.Observacao,
        d.RecebidoEm,
        d.AtualizadoEm,
        d.Versao);
}
