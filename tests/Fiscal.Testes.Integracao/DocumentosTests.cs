using System.Net;
using System.Net.Http.Json;
using System.Text;
using Fiscal.Aplicacao;
using Fiscal.Aplicacao.Documentos;
using Fiscal.Dominio.Documentos;
using Fiscal.Testes.Comum;
using FluentAssertions;
using Microsoft.Data.Sqlite;

namespace Fiscal.Testes.Integracao;

public class DocumentosTests
{
    private ApiDeTeste _api = null!;
    private HttpClient _cliente = null!;

    [SetUp]
    public void Iniciar()
    {
        _api = new ApiDeTeste();
        _cliente = _api.CriarCliente();
    }

    [TearDown]
    public async Task Encerrar()
    {
        _cliente.Dispose();
        await _api.DisposeAsync();
    }

    [Test]
    public async Task Sem_api_key_nao_acessa()
    {
        var resposta = await _api.CreateClient().GetAsync("/api/documentos");

        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Mesmo_xml_enviado_ao_mesmo_tempo_grava_um_so_documento()
    {
        var xml = GeradorNfe.Criar(1);

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => ApiDeTeste.EnviarXmlAsync(_cliente, xml)));

        respostas.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        respostas.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(4);
        (await ListarAsync("")).Total.Should().Be(1);
    }

    [Test]
    public async Task Mesma_chave_com_outro_conteudo_retorna_conflito()
    {
        await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(1, valor: "100.00"));

        var resposta = await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(1, valor: "999.00"));

        resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Lista_com_filtros_e_paginacao()
    {
        await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(1, data: "2026-11-30"));
        await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(2, data: "2026-12-01"));
        await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(3, data: "2026-12-31"));
        await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(4, cnpj: "11444777000161", uf: "MG"));

        var pagina = await ListarAsync(
            "?cnpjEmitente=11.222.333/0001-81&uf=SP&dataInicial=2026-12-01&dataFinal=2026-12-31&tamanho=1");

        pagina.Total.Should().Be(2);
        pagina.Itens.Should().ContainSingle().Which.Numero.Should().Be("3");
        pagina.Itens[0].EmitenteDocumento.Should().Be("11.***.***/0001-**");
    }

    [Test]
    public async Task Atualizacao_com_versao_antiga_e_recusada()
    {
        var documento = await CriarAsync(1);
        var dados = new { situacao = "Conferido", observacao = "ok", versao = documento.Versao };

        var primeira = await _cliente.PutAsJsonAsync($"/api/documentos/{documento.Id}", dados);
        var segunda = await _cliente.PutAsJsonAsync($"/api/documentos/{documento.Id}", dados);

        primeira.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ApiDeTeste.LerAsync<DetalheDocumento>(primeira)).Situacao.Should().Be(SituacaoDocumento.Conferido);
        segunda.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Documento_excluido_some_e_volta_se_for_reenviado()
    {
        var documento = await CriarAsync(1);
        var endereco = $"/api/documentos/{documento.Id}";

        (await _cliente.DeleteAsync(endereco)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _cliente.GetAsync(endereco)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(1));
        (await _cliente.GetAsync(endereco)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task Dados_pessoais_ficam_ilegiveis_no_banco()
    {
        var documento = await CriarAsync(1);

        // Descarrega o WAL para que tudo esteja no arquivo principal.
        await using (var conexao = new SqliteConnection($"Data Source={_api.ArquivoBanco};Pooling=False"))
        {
            await conexao.OpenAsync();
            await using var comando = conexao.CreateCommand();
            comando.CommandText = "PRAGMA wal_checkpoint(TRUNCATE)";
            await comando.ExecuteNonQueryAsync();
        }

        var conteudo = Encoding.Latin1.GetString(await LerBancoAsync());

        conteudo.Should().Contain(documento.Id.ToString().ToUpperInvariant());
        conteudo.Should().NotContain(GeradorNfe.CpfDestinatario)
            .And.NotContain(GeradorNfe.Cnpj)
            .And.NotContain("Maria de Teste");
    }

    private async Task<byte[]> LerBancoAsync()
    {
        await using var arquivo = new FileStream(
            _api.ArquivoBanco, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var memoria = new MemoryStream();
        await arquivo.CopyToAsync(memoria);
        return memoria.ToArray();
    }

    private async Task<DetalheDocumento> CriarAsync(int numero)
    {
        var resposta = await ApiDeTeste.EnviarXmlAsync(_cliente, GeradorNfe.Criar(numero));
        resposta.StatusCode.Should().Be(HttpStatusCode.Created);
        return await ApiDeTeste.LerAsync<DetalheDocumento>(resposta);
    }

    private async Task<Pagina<ItemDocumento>> ListarAsync(string filtros) =>
        await ApiDeTeste.LerAsync<Pagina<ItemDocumento>>(await _cliente.GetAsync("/api/documentos" + filtros));
}
