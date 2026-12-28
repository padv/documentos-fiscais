using Fiscal.Dominio.Documentos;

namespace Fiscal.Aplicacao.Documentos;

public interface ILeitorXmlFiscal
{
    XmlLido Ler(byte[] conteudo);
}

public sealed record XmlLido(DadosDocumento Dados, string Texto, string Hash);
