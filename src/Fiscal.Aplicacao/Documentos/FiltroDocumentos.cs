using System.ComponentModel;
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

    /// <summary>Início do período de emissão, no formato 2026-12-01.</summary>
    public DateOnly? DataInicial { get; set; }

    /// <summary>Fim do período de emissão. O dia informado entra na busca.</summary>
    public DateOnly? DataFinal { get; set; }

    [Range(1, 100_000)]
    [DefaultValue(1)]
    public int Pagina { get; set; } = 1;

    /// <summary>Itens por página, até 100.</summary>
    [Range(1, 100)]
    [DefaultValue(20)]
    public int Tamanho { get; set; } = 20;
}
