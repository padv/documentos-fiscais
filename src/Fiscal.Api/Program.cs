using System.Text.Json.Serialization;
using Fiscal.Api;
using Fiscal.Api.Seguranca;
using Fiscal.Aplicacao.Documentos;
using Fiscal.Infraestrutura;
using Fiscal.Infraestrutura.Mensageria;
using Fiscal.Infraestrutura.Persistencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AdicionarInfraestrutura(builder.Configuration);
builder.Services.AddScoped<ServicoDocumentos>();
builder.Services.AddHostedService<PublicadorOutbox>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeErros>();

var apiKey = builder.Configuration["Autenticacao:ApiKey"];
if (string.IsNullOrWhiteSpace(apiKey))
    throw new InvalidOperationException("Configure Autenticacao:ApiKey. Veja o README.");

builder.Services.AddAuthentication(AutenticacaoApiKey.Esquema)
    .AddScheme<OpcoesApiKey, AutenticacaoApiKey>(AutenticacaoApiKey.Esquema, o => o.Chave = apiKey);

// Todo endpoint exige autenticação, a menos que diga o contrário.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "API de documentos fiscais", Version = "v1" });

    o.DescribeAllParametersInCamelCase();

    foreach (var arquivo in Directory.GetFiles(AppContext.BaseDirectory, "Fiscal.*.xml"))
        o.IncludeXmlComments(arquivo);

    o.AddSecurityDefinition(AutenticacaoApiKey.Esquema, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = AutenticacaoApiKey.Cabecalho
    });
    o.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(AutenticacaoApiKey.Esquema, documento)] = []
    });
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var escopo = app.Services.CreateScope())
    await escopo.ServiceProvider.GetRequiredService<FiscalContexto>().Database.MigrateAsync();

await app.RunAsync();
