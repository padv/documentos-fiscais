using Fiscal.Dominio;
using Fiscal.Dominio.Documentos;
using FluentAssertions;

namespace Fiscal.Testes.Unidade.Dominio;

public class ChaveAcessoTests
{
    private const string ChaveNfe = "35080599999090910270550010000000015180051273";

    [Test]
    public void Recusa_chave_com_digito_verificador_errado()
    {
        var acao = () => ChaveAcesso.Criar(TipoDocumento.NFe, ChaveNfe[..43] + "4");

        acao.Should().Throw<RegraDeNegocioException>();
    }

    [Test]
    public void Chave_de_nfse_tem_50_posicoes()
    {
        var chave = new string('1', 50);

        ChaveAcesso.Criar(TipoDocumento.NFSe, chave).Valor.Should().Be(chave);

        var acao = () => ChaveAcesso.Criar(TipoDocumento.NFSe, ChaveNfe);
        acao.Should().Throw<RegraDeNegocioException>();
    }

    [Test]
    public void Nao_expoe_o_cnpj_ao_virar_texto()
    {
        $"{ChaveAcesso.Criar(TipoDocumento.NFe, ChaveNfe)}".Should().Be("***80051273");
    }
}
