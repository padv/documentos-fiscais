using Fiscal.Dominio;
using Fiscal.Dominio.Documentos;
using FluentAssertions;

namespace Fiscal.Testes.Unidade.Dominio;

public class CpfCnpjTests
{
    [TestCase("529.982.247-25", "52998224725")]
    [TestCase("11.222.333/0001-81", "11222333000181")]
    [TestCase("12.abc.345/01de-35", "12ABC34501DE35")]
    public void Aceita_documento_valido_e_remove_pontuacao(string texto, string esperado)
    {
        CpfCnpj.Criar(texto).Valor.Should().Be(esperado);
    }

    [TestCase("")]
    [TestCase("529.982.247-26")]
    [TestCase("11.222.333/0001-82")]
    [TestCase("00.000.000/0000-00")]
    public void Recusa_documento_invalido(string texto)
    {
        var acao = () => CpfCnpj.Criar(texto);

        acao.Should().Throw<RegraDeNegocioException>();
    }

    [TestCase("52998224725", "***.982.247-**")]
    [TestCase("11222333000181", "11.***.***/0001-**")]
    public void Mostra_somente_a_versao_mascarada_ao_virar_texto(string numero, string esperado)
    {
        $"{CpfCnpj.Criar(numero)}".Should().Be(esperado);
    }
}
