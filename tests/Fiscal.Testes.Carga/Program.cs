using System.Text;
using Fiscal.Testes.Comum;
using NBomber.Contracts;
using NBomber.CSharp;

// Uso: dotnet run -c Release --project tests/Fiscal.Testes.Carga -- <api-key> [url]
if (args.Length == 0)
{
    Console.WriteLine("Informe a API key: dotnet run -c Release --project tests/Fiscal.Testes.Carga -- <api-key> [url]");
    return;
}

using var http = new HttpClient { BaseAddress = new Uri(args.Length > 1 ? args[1] : "http://localhost:5080") };
http.DefaultRequestHeaders.Add("X-Api-Key", args[0]);

var emitentes = Enumerable.Range(1, 50).Select(i => GeradorNfe.CriarCnpj(10_000_000 + i)).ToArray();

// Começa em um número aleatório para que outra execução não reenvie as mesmas notas.
var numero = Random.Shared.Next(1, 90_000_000);
var duracao = TimeSpan.FromSeconds(30);

var ingestao = Scenario.Create("ingestao", async _ =>
    {
        var atual = Interlocked.Increment(ref numero);
        var xml = GeradorNfe.Criar(atual, emitentes[atual % emitentes.Length]);

        using var formulario = new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes(xml)), "arquivo", "nota.xml" }
        };
        using var resposta = await http.PostAsync("/api/documentos", formulario);

        return Resultado(resposta);
    })
    .WithoutWarmUp()
    .WithLoadSimulations(Simulation.Inject(rate: 50, interval: TimeSpan.FromSeconds(1), during: duracao));

var consulta = Scenario.Create("consulta", async _ =>
    {
        var cnpj = emitentes[Random.Shared.Next(emitentes.Length)];
        using var resposta = await http.GetAsync(
            $"/api/documentos?cnpjEmitente={cnpj}&dataInicial=2026-12-01&dataFinal=2026-12-31");
        await resposta.Content.ReadAsByteArrayAsync();

        return Resultado(resposta);
    })
    .WithoutWarmUp()
    .WithLoadSimulations(Simulation.Inject(rate: 100, interval: TimeSpan.FromSeconds(1), during: duracao));

NBomberRunner
    .RegisterScenarios(ingestao, consulta)
    .WithReportFolder("relatorios-carga")
    .Run();

static IResponse Resultado(HttpResponseMessage resposta)
{
    var status = ((int)resposta.StatusCode).ToString();
    return resposta.IsSuccessStatusCode ? Response.Ok(statusCode: status) : Response.Fail(statusCode: status);
}
