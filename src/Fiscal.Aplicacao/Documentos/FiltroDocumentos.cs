using System.ComponentModel.DataAnnotations;
using Fiscal.Dominio.Documentos;

namespace Fiscal.Aplicacao.Documentos;

public sealed class FiltroDocumentos
{
    /// <summary>CPF ou CNPJ do emitente, com ou sem pontuação.</summary>
    public string? CnpjEmitente { get; set; }

    /// <summary>UF do emitente.</summary>
    [StringLength(2, MinimumLength = 2)]
    public string? Uf { get; set; }

    public TipoDocumento? Tipo { get; set; }
    public DateOnly? DataInicial { get; set; }
    public DateOnly? DataFinal { get; set; }

    [Range(1, 100_000)]
    public int Pagina { get; set; } = 1;

    [Range(1, 100)]
    public int Tamanho { get; set; } = 20;
}
