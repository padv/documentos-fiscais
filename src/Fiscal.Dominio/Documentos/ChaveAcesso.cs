using System.Text.RegularExpressions;

namespace Fiscal.Dominio.Documentos;

public sealed partial record ChaveAcesso
{
    private ChaveAcesso(string valor) => Valor = valor;

    public string Valor { get; }

    public static ChaveAcesso Criar(TipoDocumento tipo, string? texto)
    {
        var valor = texto?.Trim() ?? "";

        // Na NFS-e conferimos apenas o formato de 50 posições.
        var valida = tipo == TipoDocumento.NFSe
            ? FormatoNfse().IsMatch(valor)
            : FormatoNfeCte().IsMatch(valor) && Modulo11.CalcularDigito(valor.AsSpan(0, 43)) == valor[43];

        if (!valida)
            throw new RegraDeNegocioException($"Chave de acesso de {tipo} inválida.");

        return new ChaveAcesso(valor);
    }

    // A chave contém o CNPJ do emitente, por isso só o final aparece em logs.
    public override string ToString() => $"***{Valor[^8..]}";

    // As letras são aceitas somente no trecho ocupado pelo CNPJ.
    [GeneratedRegex(@"^[0-9]{6}[0-9A-Z]{12}[0-9]{26}\z")]
    private static partial Regex FormatoNfeCte();

    [GeneratedRegex(@"^[0-9]{9}[0-9A-Z]{12}[0-9]{29}\z")]
    private static partial Regex FormatoNfse();
}
