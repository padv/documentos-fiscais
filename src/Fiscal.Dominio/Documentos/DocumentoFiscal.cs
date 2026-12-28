namespace Fiscal.Dominio.Documentos;

public class DocumentoFiscal
{
    public const int TamanhoMaximoObservacao = 500;

    // Usado pelo EF Core.
    private DocumentoFiscal() { }

    public DocumentoFiscal(DadosDocumento dados, string xml, string hashXml, DateTime agora)
    {
        if (dados.Emitente.Documento is null)
            throw new RegraDeNegocioException("O emitente precisa ter CPF ou CNPJ.");

        if (dados.ValorTotal < 0)
            throw new RegraDeNegocioException("O valor total não pode ser negativo.");

        Id = Guid.CreateVersion7();
        Tipo = dados.Tipo;
        Chave = dados.Chave;
        Numero = dados.Numero;
        Serie = dados.Serie;
        DataEmissao = dados.DataEmissao;
        Emitente = dados.Emitente;
        Destinatario = dados.Destinatario;
        ValorTotal = dados.ValorTotal;
        Xml = xml;
        HashXml = hashXml;
        Situacao = SituacaoDocumento.Recebido;
        RecebidoEm = agora;
        Versao = 1;
    }

    public Guid Id { get; private set; }
    public TipoDocumento Tipo { get; private set; }
    public ChaveAcesso Chave { get; private set; } = null!;
    public string Numero { get; private set; } = null!;
    public string? Serie { get; private set; }
    public DateTime DataEmissao { get; private set; }
    public Participante Emitente { get; private set; } = null!;
    public Participante? Destinatario { get; private set; }
    public decimal ValorTotal { get; private set; }

    public string Xml { get; private set; } = null!;
    public string HashXml { get; private set; } = null!;

    public SituacaoDocumento Situacao { get; private set; }
    public string? Observacao { get; private set; }

    public DateTime RecebidoEm { get; private set; }
    public DateTime? AtualizadoEm { get; private set; }
    public DateTime? ExcluidoEm { get; private set; }

    /// <summary>Incrementada a cada alteração, para detectar edições simultâneas.</summary>
    public int Versao { get; private set; }

    public bool Excluido => ExcluidoEm is not null;

    /// <summary>
    /// Só os campos de controle interno mudam. O conteúdo fiscal é assinado digitalmente
    /// e precisa continuar igual ao XML.
    /// </summary>
    public void Atualizar(SituacaoDocumento situacao, string? observacao, DateTime agora)
    {
        if (Excluido)
            throw new RegraDeNegocioException("Não é possível atualizar um documento excluído.");

        if (!Enum.IsDefined(situacao))
            throw new RegraDeNegocioException("Situação inválida.");

        observacao = string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim();

        if (observacao?.Length > TamanhoMaximoObservacao)
            throw new RegraDeNegocioException($"A observação aceita até {TamanhoMaximoObservacao} caracteres.");

        Situacao = situacao;
        Observacao = observacao;
        RegistrarAlteracao(agora);
    }

    public void Excluir(DateTime agora)
    {
        if (Excluido)
            return;

        ExcluidoEm = agora;
        RegistrarAlteracao(agora);
    }

    public void Restaurar(DateTime agora)
    {
        if (!Excluido)
            return;

        ExcluidoEm = null;
        RegistrarAlteracao(agora);
    }

    private void RegistrarAlteracao(DateTime agora)
    {
        AtualizadoEm = agora;
        Versao++;
    }
}
