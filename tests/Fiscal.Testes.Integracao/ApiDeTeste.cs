using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Fiscal.Infraestrutura.Mensageria;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;

namespace Fiscal.Testes.Integracao;

/// <summary>Sobe a API em memória com um arquivo SQLite só do teste.</summary>
public class ApiDeTeste : WebApplicationFactory<Program>
{
    public const string ApiKey = "chave-de-teste";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string ArquivoBanco { get; } = Path.Combine(Path.GetTempPath(), $"fiscal-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Fiscal", $"Data Source={ArquivoBanco}");
        builder.UseSetting("Criptografia:Chave", new string('t', 32));
        builder.UseSetting("Autenticacao:ApiKey", ApiKey);

        // Estes testes não dependem do RabbitMQ.
        builder.ConfigureTestServices(servicos =>
            servicos.Remove(servicos.Single(s => s.ImplementationType == typeof(PublicadorOutbox))));
    }

    public HttpClient CriarCliente()
    {
        var cliente = CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
        return cliente;
    }

    public static Task<HttpResponseMessage> EnviarXmlAsync(HttpClient cliente, string xml)
    {
        var formulario = new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes(xml)), "arquivo", "nota.xml" }
        };
        return cliente.PostAsync("/api/documentos", formulario);
    }

    public static async Task<T> LerAsync<T>(HttpResponseMessage resposta) =>
        (await resposta.Content.ReadFromJsonAsync<T>(Json))!;

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqliteConnection.ClearAllPools();
        foreach (var sufixo in new[] { "", "-wal", "-shm" })
            File.Delete(ArquivoBanco + sufixo);
    }
}
