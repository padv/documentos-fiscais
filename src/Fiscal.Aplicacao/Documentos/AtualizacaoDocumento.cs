using System.ComponentModel.DataAnnotations;
using Fiscal.Dominio.Documentos;

namespace Fiscal.Aplicacao.Documentos;

/// <param name="Situacao">Nova situação do documento.</param>
/// <param name="Observacao" example="Confere com o pedido">Texto livre. Enviar nulo apaga a observação atual.</param>
/// <param name="Versao" example="1">Versão recebida na consulta, para não sobrescrever a alteração de outra pessoa.</param>
public sealed record AtualizacaoDocumento(
    [Required] SituacaoDocumento? Situacao,
    [StringLength(DocumentoFiscal.TamanhoMaximoObservacao)] string? Observacao,
    [Range(1, int.MaxValue)] int Versao);
