namespace Fiscal.Testes.Comum;

/// <summary>Monta NFes fictícias com chave de acesso válida.</summary>
public static class GeradorNfe
{
    public const string Cnpj = "11222333000181";
    public const string CpfDestinatario = "52998224725";

    public static string Criar(int numero, string cnpj = Cnpj, string uf = "SP", string data = "2026-12-10", string valor = "100.00")
    {
        var semDigito = $"352612{cnpj}55001{numero:D9}1{numero:D8}";
        var chave = semDigito + Digito(semDigito);

        return $"""
            <nfeProc versao="4.00" xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe{chave}" versao="4.00">
              <ide><mod>55</mod><serie>1</serie><nNF>{numero}</nNF><dhEmi>{data}T10:00:00-03:00</dhEmi></ide>
              <emit><CNPJ>{cnpj}</CNPJ><xNome>Empresa de Teste</xNome><enderEmit><UF>{uf}</UF></enderEmit></emit>
              <dest><CPF>{CpfDestinatario}</CPF><xNome>Maria de Teste</xNome><enderDest><UF>RJ</UF></enderDest></dest>
              <total><ICMSTot><vNF>{valor}</vNF></ICMSTot></total>
            </infNFe></NFe></nfeProc>
            """;
    }

    /// <summary>CNPJ válido a partir dos oito primeiros dígitos.</summary>
    public static string CriarCnpj(int raiz)
    {
        var cnpj = $"{raiz:D8}0001";
        cnpj += Digito(cnpj);
        return cnpj + Digito(cnpj);
    }

    private static int Digito(string texto)
    {
        var soma = texto.Reverse().Select((c, i) => (c - '0') * (i % 8 + 2)).Sum();
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
