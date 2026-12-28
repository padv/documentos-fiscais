using Fiscal.Infraestrutura.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Fiscal.Infraestrutura.Persistencia;

/// <summary>Usada apenas pelo "dotnet ef", que gera as migrations sem precisar da chave real.</summary>
public class FabricaContextoMigrations : IDesignTimeDbContextFactory<FiscalContexto>
{
    public FiscalContexto CreateDbContext(string[] args)
    {
        var opcoes = new DbContextOptionsBuilder<FiscalContexto>().UseSqlite("Data Source=migrations.db").Options;
        return new FiscalContexto(opcoes, new ProtetorDados(new string('x', 32)));
    }
}
