using System.Text;
using Fiscal.Infraestrutura.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Fiscal.Infraestrutura.Mensageria;

/// <summary>Publica no RabbitMQ os eventos gravados na tabela Outbox.</summary>
public class PublicadorOutbox(
    IServiceScopeFactory escopos,
    IOptions<OpcoesRabbitMq> opcoes,
    ILogger<PublicadorOutbox> logger) : BackgroundService
{
    private const int TamanhoLote = 100;

    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan EsperaAposFalha = TimeSpan.FromSeconds(10);

    private readonly TopologiaRabbitMq _topologia = new(opcoes.Value);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ConectarEPublicarAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Os eventos continuam no banco e saem quando a conexão voltar.
                logger.LogWarning("Falha ao publicar eventos: {Erro}. Nova tentativa em {Espera}s",
                    ex.Message, EsperaAposFalha.TotalSeconds);
                await Task.Delay(EsperaAposFalha, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    private async Task ConectarEPublicarAsync(CancellationToken ct)
    {
        var fabrica = new ConnectionFactory { Uri = new Uri(opcoes.Value.Url), AutomaticRecoveryEnabled = false };
        await using var conexao = await fabrica.CreateConnectionAsync(ct);

        // Com as confirmações ligadas, BasicPublishAsync só termina quando o RabbitMQ aceita a mensagem.
        await using var canal = await conexao.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), ct);
        await _topologia.DeclararAsync(canal, ct);

        while (true)
        {
            var publicados = await PublicarLoteAsync(canal, ct);
            if (publicados < TamanhoLote)
                await Task.Delay(Intervalo, ct);
        }
    }

    private async Task<int> PublicarLoteAsync(IChannel canal, CancellationToken ct)
    {
        await using var escopo = escopos.CreateAsyncScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<FiscalContexto>();

        var mensagens = await contexto.Outbox
            .AsNoTracking()
            .OrderBy(m => m.CriadaEm)
            .Take(TamanhoLote)
            .ToListAsync(ct);

        foreach (var mensagem in mensagens)
        {
            var propriedades = new BasicProperties
            {
                MessageId = mensagem.Id.ToString(),
                ContentType = "application/json",
                Persistent = true
            };

            await canal.BasicPublishAsync(
                _topologia.Exchange, mensagem.Tipo, mandatory: true, propriedades,
                Encoding.UTF8.GetBytes(mensagem.Conteudo), ct);
        }

        // Apaga o lote de uma vez para ocupar menos a escrita do SQLite. Se o processo cair antes disso,
        // os eventos saem de novo, e o consumidor aceita repetição.
        if (mensagens.Count > 0)
        {
            var ids = mensagens.Select(m => m.Id).ToList();
            await contexto.Outbox.Where(m => ids.Contains(m.Id)).ExecuteDeleteAsync(ct);
        }

        return mensagens.Count;
    }
}
