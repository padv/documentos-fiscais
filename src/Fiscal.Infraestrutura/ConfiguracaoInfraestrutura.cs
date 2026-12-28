using Fiscal.Aplicacao.Documentos;
using Fiscal.Aplicacao.Resumos;
using Fiscal.Infraestrutura.Mensageria;
using Fiscal.Infraestrutura.Persistencia;
using Fiscal.Infraestrutura.Seguranca;
using Fiscal.Infraestrutura.Xml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fiscal.Infraestrutura;

public static class ConfiguracaoInfraestrutura
{
    public static IServiceCollection AdicionarInfraestrutura(this IServiceCollection servicos, IConfiguration configuracao)
    {
        servicos.AddSingleton(TimeProvider.System);
        servicos.AddSingleton(new ProtetorDados(configuracao["Criptografia:Chave"]));
        servicos.AddSingleton<ILeitorXmlFiscal, LeitorXmlFiscal>();

        servicos.AddDbContext<FiscalContexto>(o => o.UseSqlite(configuracao.GetConnectionString("Fiscal")));
        servicos.AddScoped<IRepositorioDocumentos, RepositorioDocumentos>();
        servicos.AddScoped<IRepositorioResumos, RepositorioResumos>();

        servicos.Configure<OpcoesRabbitMq>(configuracao.GetSection("RabbitMq"));

        return servicos;
    }
}
