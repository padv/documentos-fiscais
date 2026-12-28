using System.Text.RegularExpressions;

namespace Fiscal.Dominio.Documentos;

public sealed partial record CpfCnpj
{
    private CpfCnpj(string valor) => Valor = valor;

    /// <summary>Número completo, sem pontuação. Não deve ir para logs nem para respostas da API.</summary>
    public string Valor { get; }

    public bool EhCpf => Valor.Length == 11;

    public string Mascarado => EhCpf
        ? $"***.{Valor[3..6]}.{Valor[6..9]}-**"
        : $"{Valor[..2]}.***.***/{Valor[8..12]}-**";

    public static CpfCnpj Criar(string? texto)
    {
        var valor = Pontuacao().Replace(texto ?? "", "").ToUpperInvariant();

        if (!CpfValido(valor) && !CnpjValido(valor))
            throw new RegraDeNegocioException("CPF ou CNPJ inválido.");

        return new CpfCnpj(valor);
    }

    // Evita vazar o número completo quando o objeto é interpolado em um log.
    public override string ToString() => Mascarado;

    private static bool CnpjValido(string valor)
    {
        if (!FormatoCnpj().IsMatch(valor) || TodosIguais(valor))
            return false;

        return Modulo11.CalcularDigito(valor.AsSpan(0, 12)) == valor[12]
            && Modulo11.CalcularDigito(valor.AsSpan(0, 13)) == valor[13];
    }

    private static bool CpfValido(string valor)
    {
        if (!FormatoCpf().IsMatch(valor) || TodosIguais(valor))
            return false;

        return DigitoCpf(valor, 9) == valor[9]
            && DigitoCpf(valor, 10) == valor[10];
    }

    private static char DigitoCpf(string valor, int tamanho)
    {
        var soma = 0;
        for (var i = 0; i < tamanho; i++)
            soma += (valor[i] - '0') * (tamanho + 1 - i);

        var resto = soma % 11;
        return resto < 2 ? '0' : (char)('0' + 11 - resto);
    }

    private static bool TodosIguais(string valor) => valor.All(c => c == valor[0]);

    [GeneratedRegex(@"[.\-/\s]")]
    private static partial Regex Pontuacao();

    [GeneratedRegex(@"^[0-9]{11}\z")]
    private static partial Regex FormatoCpf();

    [GeneratedRegex(@"^[0-9A-Z]{12}[0-9]{2}\z")]
    private static partial Regex FormatoCnpj();
}
