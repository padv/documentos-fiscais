using System.Text;
using Fiscal.Dominio;
using Fiscal.Dominio.Documentos;
using Fiscal.Infraestrutura.Xml;
using FluentAssertions;

namespace Fiscal.Testes.Unidade.Xml;

public class LeitorXmlFiscalTests
{
    private readonly LeitorXmlFiscal _leitor = new();

    [TestCase("nfe.xml", TipoDocumento.NFe, "1234", 150.75)]
    [TestCase("cte.xml", TipoDocumento.CTe, "987", 320.00)]
    [TestCase("nfse.xml", TipoDocumento.NFSe, "56", 500.00)]
    public void Le_os_tres_tipos_de_documento(string arquivo, TipoDocumento tipo, string numero, decimal valor)
    {
        var conteudo = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "exemplos", arquivo));

        var dados = _leitor.Ler(conteudo).Dados;

        dados.Tipo.Should().Be(tipo);
        dados.Numero.Should().Be(numero);
        dados.ValorTotal.Should().Be(valor);
        dados.Emitente.Uf.Should().Be("SP");
        dados.Destinatario!.Documento.Should().NotBeNull();
    }

    [TestCase("isto não é um xml")]
    [TestCase("<pedido><numero>1</numero></pedido>")]
    [TestCase("<!DOCTYPE a [<!ENTITY x SYSTEM \"file:///c:/windows/win.ini\">]><a>&x;</a>")]
    public void Recusa_arquivo_que_nao_e_documento_fiscal(string texto)
    {
        var acao = () => _leitor.Ler(Encoding.UTF8.GetBytes(texto));

        acao.Should().Throw<RegraDeNegocioException>();
    }
}
