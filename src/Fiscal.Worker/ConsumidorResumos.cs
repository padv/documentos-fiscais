using System.Text.Json;
using Fiscal.Aplicacao.Eventos;
using Fiscal.Aplicacao.Resumos;
using Fiscal.Infraestrutura.Mensageria;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Fiscal.Worker;

/// <summary>Atualiza o resumo mensal do emitente a cada documento recebido ou excluído.</summary>
public class ConsumidorResumos(
    IServiceScopeFactory escopos,
    IOptions<OpcoesRabbitMq> opcoes,
    ILogger<ConsumidorResumos> logger) : BackgroundService
{
    private const string CabecalhoTentativa = "x-tentativa";

    private static readonly TimeSpan EsperaReconexao = TimeSpan.FromSeconds(10);

    private readonly TopologiaRabbitMq _topologia = new(opcoes.Value);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ConsumirAteDesconectarAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Sem conexão com o RabbitMQ: {Erro}. Nova tentativa em {Espera}s",
                    ex.Message, EsperaReconexao.TotalSeconds);
                await Task.Delay(EsperaReconexao, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task ConsumirAteDesconectarAsync(CancellationToken ct)
    {
        var fabrica = new ConnectionFactory { Uri = new Uri(opcoes.Value.Url), AutomaticRecoveryEnabled = false };
        await using var conexao = await fabrica.CreateConnectionAsync(ct);
        await using var canal = await conexao.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), ct);

        await _topologia.DeclararAsync(canal, ct);
        await canal.BasicQosAsync(0, prefetchCount: 10, global: false, ct);

        var desconectado = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        canal.ChannelShutdownAsync += (_, motivo) =>
        {
            desconectado.TrySetException(new InvalidOperationException(motivo.ReplyText));
            return Task.CompletedTask;
        };

        var consumidor = new AsyncEventingBasicConsumer(canal);
        consumidor.ReceivedAsync += (_, entrega) => TratarAsync(canal, entrega, ct);
        await canal.BasicConsumeAsync(_topologia.Fila, autoAck: false, consumidor, ct);

        logger.LogInformation("Consumindo a fila {Fila}", _topologia.Fila);
        await desconectado.Task.WaitAsync(ct);
    }

    private async Task TratarAsync(IChannel canal, BasicDeliverEventArgs entrega, CancellationToken ct)
    {
        try
        {
            var evento = JsonSerializer.Deserialize<EventoDocumento>(entrega.Body.Span)
                ?? throw new JsonException("Mensagem vazia.");

            await using var escopo = escopos.CreateAsyncScope();
            var resumos = escopo.ServiceProvider.GetRequiredService<IRepositorioResumos>();
            await resumos.RecalcularAsync(evento.DocumentoId, ct);

            logger.LogInformation("Resumo atualizado após {Tipo} do documento {Id}", evento.Tipo, evento.DocumentoId);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Sem ack, a mensagem volta para a fila quando o Worker desconectar.
            return;
        }
        catch (JsonException ex)
        {
            // Tentar de novo não conserta uma mensagem malformada.
            await EnviarParaErrosAsync(canal, entrega, ex, ct);
        }
        catch (Exception ex)
        {
            await ReagendarAsync(canal, entrega, ex, ct);
        }

        await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false, ct);
    }

    private async Task ReagendarAsync(IChannel canal, BasicDeliverEventArgs entrega, Exception erro, CancellationToken ct)
    {
        var tentativa = LerTentativa(entrega) + 1;
        if (tentativa > opcoes.Value.Esperas.Length)
        {
            await EnviarParaErrosAsync(canal, entrega, erro, ct);
            return;
        }

        logger.LogWarning(erro, "Falha na mensagem {Id}. Nova tentativa ({Tentativa}) em {Espera}s",
            entrega.BasicProperties.MessageId, tentativa, opcoes.Value.Esperas[tentativa - 1].TotalSeconds);

        await EncaminharAsync(canal, entrega, _topologia.FilaEspera(tentativa), tentativa, ct);
    }

    private Task EnviarParaErrosAsync(IChannel canal, BasicDeliverEventArgs entrega, Exception erro, CancellationToken ct)
    {
        logger.LogError(erro, "Mensagem {Id} enviada para a fila de erros", entrega.BasicProperties.MessageId);
        return EncaminharAsync(canal, entrega, _topologia.FilaErros, LerTentativa(entrega), ct);
    }

    // O ack da mensagem original só acontece depois que o RabbitMQ confirma a cópia, então nada se perde.
    private static async Task EncaminharAsync(
        IChannel canal, BasicDeliverEventArgs entrega, string fila, int tentativa, CancellationToken ct)
    {
        var propriedades = new BasicProperties
        {
            MessageId = entrega.BasicProperties.MessageId,
            ContentType = entrega.BasicProperties.ContentType,
            Persistent = true,
            Headers = new Dictionary<string, object?> { [CabecalhoTentativa] = tentativa }
        };

        await canal.BasicPublishAsync("", fila, mandatory: true, propriedades, entrega.Body, ct);
    }

    private static int LerTentativa(BasicDeliverEventArgs entrega) =>
        entrega.BasicProperties.Headers?.TryGetValue(CabecalhoTentativa, out var valor) == true && valor is int tentativa
            ? tentativa
            : 0;
}
