namespace Fiscal.Dominio;

/// <summary>
/// Dígito verificador usado no CNPJ e na chave de acesso: pesos de 2 a 9, da direita para a esquerda.
/// </summary>
internal static class Modulo11
{
    public static char CalcularDigito(ReadOnlySpan<char> texto)
    {
        var soma = 0;
        var peso = 2;

        for (var i = texto.Length - 1; i >= 0; i--)
        {
            // No CNPJ alfanumérico cada caractere vale seu código ASCII menos 48,
            // o que mantém '0' a '9' valendo de 0 a 9.
            soma += (texto[i] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }

        var resto = soma % 11;
        return resto < 2 ? '0' : (char)('0' + 11 - resto);
    }
}
