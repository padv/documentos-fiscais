using RabbitMQ.Client;

namespace Fiscal.Infraestrutura.Mensageria;

/// <summary>
/// Exchange e filas usadas pelo sistema. A API e o Worker declaram as mesmas coisas ao conectar,
/// então a ordem em que sobem não importa.
/// </summary>
public class TopologiaRabbitMq(OpcoesRabbitMq opcoes)
{
    public string Exchange => $"{opcoes.Prefixo}.eventos";
    public string Fila => $"{opcoes.Prefixo}.resumos";
    public string FilaErros => $"{Fila}.erros";

    public string FilaEspera(int tentativa) =>
        $"{Fila}.espera.{opcoes.Esperas[tentativa - 1].TotalMilliseconds:0}ms";

    public async Task DeclararAsync(IChannel canal, CancellationToken ct)
    {
        await canal.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);

        await DeclararFilaAsync(canal, Fila, null, ct);
        await canal.QueueBindAsync(Fila, Exchange, "documento.*", cancellationToken: ct);
        await DeclararFilaAsync(canal, FilaErros, null, ct);

        // Ninguém consome as filas de espera. Quando o tempo vence, o RabbitMQ devolve a mensagem à fila principal.
        for (var tentativa = 1; tentativa <= opcoes.Esperas.Length; tentativa++)
        {
            var argumentos = new Dictionary<string, object?>
            {
                ["x-message-ttl"] = (long)opcoes.Esperas[tentativa - 1].TotalMilliseconds,
                ["x-dead-letter-exchange"] = "",
                ["x-dead-letter-routing-key"] = Fila
            };
            await DeclararFilaAsync(canal, FilaEspera(tentativa), argumentos, ct);
        }
    }

    private static Task DeclararFilaAsync(
        IChannel canal, string nome, Dictionary<string, object?>? argumentos, CancellationToken ct) =>
        canal.QueueDeclareAsync(
            nome, durable: true, exclusive: false, autoDelete: false, arguments: argumentos, cancellationToken: ct);
}
