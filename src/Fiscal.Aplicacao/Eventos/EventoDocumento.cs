namespace Fiscal.Aplicacao.Eventos;

/// <summary>
/// Leva apenas o identificador do documento. Quem consome busca o resto no banco,
/// assim nenhum dado pessoal passa pela fila.
/// </summary>
public sealed record EventoDocumento(Guid Id, string Tipo, Guid DocumentoId, DateTime OcorridoEm)
{
    public const string Processado = "documento.processado";
    public const string Excluido = "documento.excluido";

    public static EventoDocumento Criar(string tipo, Guid documentoId, DateTime agora) =>
        new(Guid.CreateVersion7(), tipo, documentoId, agora);
}
