namespace Fiscal.Dominio.Documentos;

/// <summary>Dados extraídos do XML.</summary>
public sealed class DadosDocumento
{
    public required TipoDocumento Tipo { get; init; }
    public required ChaveAcesso Chave { get; init; }
    public required string Numero { get; init; }
    public string? Serie { get; init; }

    /// <summary>Data e hora no fuso do emitente, como impressas no documento.</summary>
    public required DateTime DataEmissao { get; init; }

    public required Participante Emitente { get; init; }
    public Participante? Destinatario { get; init; }
    public required decimal ValorTotal { get; init; }
}
