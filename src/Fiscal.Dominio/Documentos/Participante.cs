namespace Fiscal.Dominio.Documentos;

/// <summary>
/// Emitente ou destinatário. O documento é nulo quando o destinatário é estrangeiro ou não foi identificado.
/// </summary>
public sealed record Participante(CpfCnpj? Documento, string? Nome, string? Uf)
{
    // O ToString gerado pelo record exporia o nome.
    public override string ToString() => Documento?.Mascarado ?? "não identificado";
}
