using Fiscal.Api.Controllers;
using Fiscal.Aplicacao.Documentos;
using Fiscal.Dominio.Documentos;
using FluentAssertions;
using NetArchTest.Rules;

namespace Fiscal.Testes.Arquitetura;

public class CamadasTests
{
    [Test]
    public void Dominio_nao_depende_de_outras_camadas_nem_de_bibliotecas()
    {
        var resultado = Types.InAssembly(typeof(DocumentoFiscal).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Fiscal.Aplicacao", "Fiscal.Infraestrutura", "Fiscal.Api", "Fiscal.Worker",
                "Microsoft", "RabbitMQ")
            .GetResult();

        resultado.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Test]
    public void Aplicacao_nao_conhece_banco_nem_mensageria()
    {
        var resultado = Types.InAssembly(typeof(ServicoDocumentos).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "Fiscal.Infraestrutura", "Fiscal.Api", "Fiscal.Worker",
                "Microsoft.EntityFrameworkCore", "RabbitMQ")
            .GetResult();

        resultado.FailingTypeNames.Should().BeNullOrEmpty();
    }

    [Test]
    public void Controllers_nao_acessam_a_infraestrutura_diretamente()
    {
        var resultado = Types.InAssembly(typeof(DocumentosController).Assembly)
            .That().ResideInNamespace("Fiscal.Api.Controllers")
            .ShouldNot()
            .HaveDependencyOn("Fiscal.Infraestrutura")
            .GetResult();

        resultado.FailingTypeNames.Should().BeNullOrEmpty();
    }
}
