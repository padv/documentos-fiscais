namespace Fiscal.Infraestrutura.Persistencia;

/// <summary>Evento gravado junto com o documento, à espera de publicação no RabbitMQ.</summary>
public class MensagemOutbox
{
    public Guid Id { get; init; }
    public required string Tipo { get; init; }
    public required string Conteudo { get; init; }
    public DateTime CriadaEm { get; init; }
}
