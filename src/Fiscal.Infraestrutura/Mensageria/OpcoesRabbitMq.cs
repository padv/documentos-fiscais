namespace Fiscal.Infraestrutura.Mensageria;

public class OpcoesRabbitMq
{
    public string Url { get; set; } = "";

    /// <summary>Início do nome das filas. Os testes trocam para não misturar mensagens.</summary>
    public string Prefixo { get; set; } = "fiscal";

    /// <summary>Espera antes de cada nova tentativa. Depois da última, a mensagem vai para a fila de erros.</summary>
    public TimeSpan[] Esperas { get; init; } =
    [
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(2)
    ];
}
