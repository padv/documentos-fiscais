using System.Globalization;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Linq;
using Fiscal.Aplicacao.Documentos;
using Fiscal.Dominio;
using Fiscal.Dominio.Documentos;

namespace Fiscal.Infraestrutura.Xml;

public class LeitorXmlFiscal : ILeitorXmlFiscal
{
    private static readonly XNamespace Nfe = "http://www.portalfiscal.inf.br/nfe";
    private static readonly XNamespace Cte = "http://www.portalfiscal.inf.br/cte";
    private static readonly XNamespace Nfse = "http://www.sped.fazenda.gov.br/nfse";

    // DTD proibido: evita XXE e a expansão de entidades ("billion laughs").
    private static readonly XmlReaderSettings Configuracao = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null
    };

    public XmlLido Ler(byte[] conteudo)
    {
        var xml = Carregar(conteudo);
        var hash = Convert.ToHexString(SHA256.HashData(conteudo));

        return new XmlLido(ExtrairDados(xml), ComoTexto(xml), hash);
    }

    private static XDocument Carregar(byte[] conteudo)
    {
        try
        {
            using var leitor = XmlReader.Create(new MemoryStream(conteudo), Configuracao);
            return XDocument.Load(leitor, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException)
        {
            throw new RegraDeNegocioException("O arquivo não é um XML válido.");
        }
    }

    private static DadosDocumento ExtrairDados(XDocument xml)
    {
        var notas = xml.Descendants()
            .Where(e => e.Name == Nfe + "infNFe" || e.Name == Cte + "infCte" || e.Name == Nfse + "infNFSe")
            .ToList();

        if (notas.Count == 0)
            throw new RegraDeNegocioException("O XML não é uma NFe, um CTe ou uma NFSe do padrão nacional.");

        if (notas.Count > 1)
            throw new RegraDeNegocioException("Envie um documento fiscal por arquivo.");

        var nota = notas[0];

        if (nota.Name.Namespace == Nfe)
            return LerNfe(nota);

        return nota.Name.Namespace == Cte ? LerCte(nota) : LerNfse(nota);
    }

    private static DadosDocumento LerNfe(XElement inf) => new()
    {
        Tipo = TipoDocumento.NFe,
        Chave = LerChave(inf, TipoDocumento.NFe, "NFe"),
        Numero = Obrigatorio(inf, "ide/nNF"),
        Serie = Opcional(inf, "ide/serie"),
        DataEmissao = LerData(inf, "ide/dhEmi"),
        Emitente = LerParticipante(inf, "emit", "enderEmit/UF")!,
        Destinatario = LerParticipante(inf, "dest", "enderDest/UF"),
        ValorTotal = LerValor(inf, "total/ICMSTot/vNF")
    };

    private static DadosDocumento LerCte(XElement inf) => new()
    {
        Tipo = TipoDocumento.CTe,
        Chave = LerChave(inf, TipoDocumento.CTe, "CTe"),
        Numero = Obrigatorio(inf, "ide/nCT"),
        Serie = Opcional(inf, "ide/serie"),
        DataEmissao = LerData(inf, "ide/dhEmi"),
        Emitente = LerParticipante(inf, "emit", "enderEmit/UF")!,
        Destinatario = LerParticipante(inf, "dest", "enderDest/UF"),
        ValorTotal = LerValor(inf, "vPrest/vTPrest")
    };

    private static DadosDocumento LerNfse(XElement inf) => new()
    {
        Tipo = TipoDocumento.NFSe,
        Chave = LerChave(inf, TipoDocumento.NFSe, "NFS"),
        Numero = Obrigatorio(inf, "nNFSe"),
        Serie = Opcional(inf, "DPS/infDPS/serie"),
        DataEmissao = LerData(inf, "DPS/infDPS/dhEmi"),
        Emitente = LerParticipante(inf, "emit", "enderNac/UF")!,
        // O endereço do tomador traz só o código do município, sem a UF.
        Destinatario = LerParticipante(inf, "DPS/infDPS/toma", null),
        ValorTotal = LerValor(inf, "DPS/infDPS/valores/vServPrest/vServ")
    };

    private static ChaveAcesso LerChave(XElement inf, TipoDocumento tipo, string prefixo)
    {
        var id = inf.Attribute("Id")?.Value ?? "";
        return ChaveAcesso.Criar(tipo, id.StartsWith(prefixo) ? id[prefixo.Length..] : id);
    }

    private static Participante? LerParticipante(XElement inf, string caminho, string? caminhoUf)
    {
        var elemento = Buscar(inf, caminho);
        if (elemento is null)
        {
            return caminho == "emit"
                ? throw new RegraDeNegocioException("O XML não informa o emitente.")
                : null;
        }

        var documento = Opcional(elemento, "CNPJ") ?? Opcional(elemento, "CPF");

        return new Participante(
            documento is null ? null : CpfCnpj.Criar(documento),
            Opcional(elemento, "xNome"),
            caminhoUf is null ? null : Opcional(elemento, caminhoUf));
    }

    private static DateTime LerData(XElement inf, string caminho)
    {
        var texto = Obrigatorio(inf, caminho);

        return DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, out var data)
            ? data.DateTime
            : throw new RegraDeNegocioException($"Data inválida no campo {caminho}.");
    }

    private static decimal LerValor(XElement inf, string caminho)
    {
        var texto = Obrigatorio(inf, caminho);

        return decimal.TryParse(texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor)
            ? valor
            : throw new RegraDeNegocioException($"Valor inválido no campo {caminho}.");
    }

    private static string Obrigatorio(XElement elemento, string caminho) =>
        Opcional(elemento, caminho)
        ?? throw new RegraDeNegocioException($"O XML não informa o campo {caminho}.");

    private static string? Opcional(XElement elemento, string caminho)
    {
        var valor = Buscar(elemento, caminho)?.Value.Trim();
        return string.IsNullOrEmpty(valor) ? null : valor;
    }

    private static XElement? Buscar(XElement elemento, string caminho)
    {
        XElement? atual = elemento;
        foreach (var nome in caminho.Split('/'))
            atual = atual?.Element(elemento.Name.Namespace + nome);

        return atual;
    }

    private static string ComoTexto(XDocument xml) =>
        xml.Declaration + xml.ToString(SaveOptions.DisableFormatting);
}
