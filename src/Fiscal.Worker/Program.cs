using Fiscal.Infraestrutura;
using Fiscal.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AdicionarInfraestrutura(builder.Configuration);
builder.Services.AddHostedService<ConsumidorResumos>();

await builder.Build().RunAsync();
