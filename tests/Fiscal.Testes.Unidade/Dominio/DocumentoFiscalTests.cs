using Fiscal.Dominio;
using Fiscal.Dominio.Documentos;
using FluentAssertions;

namespace Fiscal.Testes.Unidade.Dominio;

public class DocumentoFiscalTests
{
    private static readonly DateTime Agora = new(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);

    [Test]
    public void Atualizar_muda_a_situacao_e_incrementa_a_versao()
    {
        var documento = CriarDocumento();

        documento.Atualizar(SituacaoDocumento.Conferido, "  Conferido com o pedido  ", Agora);

        documento.Situacao.Should().Be(SituacaoDocumento.Conferido);
        documento.Observacao.Should().Be("Conferido com o pedido");
        documento.AtualizadoEm.Should().Be(Agora);
        documento.Versao.Should().Be(2);
    }

    [Test]
    public void Nao_atualiza_documento_excluido()
    {
        var documento = CriarDocumento();
        documento.Excluir(Agora);

        var acao = () => documento.Atualizar(SituacaoDocumento.Conferido, null, Agora);

        acao.Should().Throw<RegraDeNegocioException>();
    }

    private static DocumentoFiscal CriarDocumento()
    {
        var dados = new DadosDocumento
        {
            Tipo = TipoDocumento.NFe,
            Chave = ChaveAcesso.Criar(TipoDocumento.NFe, "35080599999090910270550010000000015180051273"),
            Numero = "1",
            Serie = "1",
            DataEmissao = new DateTime(2026, 12, 20, 14, 30, 0),
            Emitente = new Participante(CpfCnpj.Criar("11222333000181"), "Loja Exemplo", "SP"),
            ValorTotal = 150.75m
        };

        return new DocumentoFiscal(dados, "<nfeProc />", "hash", Agora);
    }
}
