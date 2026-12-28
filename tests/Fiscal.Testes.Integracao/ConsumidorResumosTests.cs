using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Fiscal.Aplicacao.Eventos;
using Fiscal.Aplicacao.Resumos;
using Fiscal.Infraestrutura.Mensageria;
using Fiscal.Worker;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Fiscal.Testes.Integracao;

/// <summary>Usa um RabbitMQ de verdade em localhost. Sem ele, os testes são ignorados.</summary>
public class ConsumidorResumosTests
{
    private readonly OpcoesRabbitMq _opcoes = new()
    {
        Url = "amqp://guest:guest@localhost:5672",
        Prefixo = $"teste-{Guid.NewGuid():N}",
        Esperas = [TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(200)]
    };

    private readonly ResumosInstaveis _resumos = new();
    private TopologiaRabbitMq _topologia = null!;
    private IConnection _conexao = null!;
    private IChannel _canal = null!;
    private ServiceProvider _servicos = null!;
    private ConsumidorResumos _consumidor = null!;

    [OneTimeSetUp]
    public async Task Iniciar()
    {
        try
        {
            _conexao = await new ConnectionFactory { Uri = new Uri(_opcoes.Url) }.CreateConnectionAsync();
        }
        catch (BrokerUnreachableException)
        {
            Assert.Ignore("RabbitMQ não está rodando em localhost:5672.");
        }

        _canal = await _conexao.CreateChannelAsync();
        _topologia = new TopologiaRabbitMq(_opcoes);
        await _topologia.DeclararAsync(_canal, default);

        _servicos = new ServiceCollection().AddSingleton<IRepositorioResumos>(_resumos).BuildServiceProvider();
        _consumidor = new ConsumidorResumos(
            _servicos.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(_opcoes),
            NullLogger<ConsumidorResumos>.Instance);
        await _consumidor.StartAsync(default);
    }

    [OneTimeTearDown]
    public async Task Encerrar()
    {
        if (_conexao is null)
            return;

        await _consumidor.StopAsync(default);
        _consumidor.Dispose();
        await _servicos.DisposeAsync();

        await _canal.ExchangeDeleteAsync(_topologia.Exchange);
        foreach (var fila in new[] { _topologia.Fila, _topologia.FilaErros, _topologia.FilaEspera(1), _topologia.FilaEspera(2) })
            await _canal.QueueDeleteAsync(fila);

        await _canal.DisposeAsync();
        await _conexao.DisposeAsync();
    }

    [Test, Order(1)]
    public async Task Falha_passageira_e_resolvida_tentando_de_novo()
    {
        var documento = Guid.NewGuid();
        _resumos.FalhasRestantes[documento] = 2;

        await PublicarAsync(documento);

        await EsperarAsync(() => Task.FromResult(_resumos.Recalculados.Contains(documento)));
        (await _canal.MessageCountAsync(_topologia.FilaErros)).Should().Be(0);
    }

    [Test, Order(2)]
    public async Task Falha_permanente_vai_para_a_fila_de_erros()
    {
        var documento = Guid.NewGuid();
        _resumos.FalhasRestantes[documento] = int.MaxValue;

        await PublicarAsync(documento);

        await EsperarAsync(async () => await _canal.MessageCountAsync(_topologia.FilaErros) == 1);
        _resumos.Recalculados.Should().NotContain(documento);
    }

    private async Task PublicarAsync(Guid documento)
    {
        var evento = EventoDocumento.Criar(EventoDocumento.Processado, documento, DateTime.UtcNow);
        var corpo = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evento));
        await _canal.BasicPublishAsync(_topologia.Exchange, evento.Tipo, corpo);
    }

    private static async Task EsperarAsync(Func<Task<bool>> condicao)
    {
        using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!await condicao())
            await Task.Delay(50, limite.Token);
    }

    private sealed class ResumosInstaveis : IRepositorioResumos
    {
        public ConcurrentDictionary<Guid, int> FalhasRestantes { get; } = new();
        public ConcurrentBag<Guid> Recalculados { get; } = [];

        public Task RecalcularAsync(Guid documentoId, CancellationToken ct)
        {
            if (FalhasRestantes[documentoId]-- > 0)
                throw new InvalidOperationException("Banco indisponível.");

            Recalculados.Add(documentoId);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ItemResumo>> ListarAsync(int ano, int mes, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
