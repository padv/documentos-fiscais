using Fiscal.Dominio.Documentos;
using Fiscal.Dominio.Resumos;
using Fiscal.Infraestrutura.Seguranca;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Fiscal.Infraestrutura.Persistencia;

public class FiscalContexto(DbContextOptions<FiscalContexto> opcoes, ProtetorDados protetor) : DbContext(opcoes)
{
    // Colunas que existem só no banco, usadas nas buscas por dados criptografados.
    public const string ChaveHash = "ChaveHash";
    public const string EmitenteHash = "EmitenteHash";

    public DbSet<DocumentoFiscal> Documentos => Set<DocumentoFiscal>();
    public DbSet<ResumoMensal> Resumos => Set<ResumoMensal>();
    public DbSet<MensagemOutbox> Outbox => Set<MensagemOutbox>();

    // Destinatário sem nenhum dado volta do banco como nulo, que é o que queremos.
    protected override void OnConfiguring(DbContextOptionsBuilder opcoes) => opcoes.ConfigureWarnings(
        avisos => avisos.Ignore(RelationalEventId.OptionalDependentWithoutIdentifyingPropertyWarning));

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        var textoCriptografado = new ValueConverter<string, byte[]>(
            texto => protetor.CriptografarTexto(texto),
            bytes => protetor.DescriptografarTexto(bytes));

        var cpfCnpjCriptografado = new ValueConverter<CpfCnpj, byte[]>(
            documento => protetor.CriptografarTexto(documento.Valor),
            bytes => CpfCnpj.Criar(protetor.DescriptografarTexto(bytes)));

        // O SQLite não guarda o fuso. Sem isto, as datas voltariam sem a indicação de UTC.
        var utc = new ValueConverter<DateTime, DateTime>(
            data => data,
            data => DateTime.SpecifyKind(data, DateTimeKind.Utc));

        modelo.Entity<DocumentoFiscal>(e =>
        {
            e.ToTable("Documentos");
            e.HasQueryFilter(d => d.ExcluidoEm == null);

            e.Property(d => d.Versao).IsConcurrencyToken();
            e.Property(d => d.Observacao).HasMaxLength(DocumentoFiscal.TamanhoMaximoObservacao);
            // O XML nunca muda depois de gravado, então basta comparar a referência.
            e.Property(d => d.Xml).HasConversion(
                xml => protetor.Criptografar(xml),
                bytes => protetor.Descriptografar(bytes),
                new ValueComparer<byte[]>((a, b) => ReferenceEquals(a, b), xml => xml.Length));
            e.Property(d => d.RecebidoEm).HasConversion(utc);
            e.Property(d => d.AtualizadoEm).HasConversion(utc);
            e.Property(d => d.ExcluidoEm).HasConversion(utc);
            e.Property(d => d.Chave).HasConversion(
                chave => protetor.CriptografarTexto(chave.Valor),
                bytes => LerChave(protetor.DescriptografarTexto(bytes)));

            e.OwnsOne(d => d.Emitente, p => MapearParticipante(p, cpfCnpjCriptografado, textoCriptografado));
            e.OwnsOne(d => d.Destinatario, p => MapearParticipante(p, cpfCnpjCriptografado, textoCriptografado));
            e.Navigation(d => d.Emitente).IsRequired();

            e.Property<string>(ChaveHash).HasMaxLength(64).IsRequired();
            e.Property<string>(EmitenteHash).HasMaxLength(64).IsRequired();
            e.HasIndex(ChaveHash).IsUnique();
            e.HasIndex(EmitenteHash, nameof(DocumentoFiscal.DataEmissao));
            e.HasIndex(d => new { d.DataEmissao, d.Id });
        });

        modelo.Entity<ResumoMensal>(e =>
        {
            e.ToTable("ResumosMensais");
            e.Property(r => r.Emitente).HasConversion(cpfCnpjCriptografado);
            e.Property(r => r.NomeEmitente).HasConversion((ValueConverter)textoCriptografado);
            e.Property(r => r.AtualizadoEm).HasConversion(utc);
            e.Property<string>(EmitenteHash).HasMaxLength(64).IsRequired();
            e.HasIndex(nameof(ResumoMensal.Ano), nameof(ResumoMensal.Mes), EmitenteHash).IsUnique();
        });

        modelo.Entity<MensagemOutbox>().ToTable("Outbox");
    }

    private static void MapearParticipante(
        OwnedNavigationBuilder<DocumentoFiscal, Participante> participante,
        ValueConverter cpfCnpj,
        ValueConverter texto)
    {
        participante.Property(p => p.Documento).HasConversion(cpfCnpj);
        participante.Property(p => p.Nome).HasConversion(texto);
        participante.Property(p => p.Uf).HasMaxLength(2);
    }

    private static ChaveAcesso LerChave(string valor) =>
        ChaveAcesso.Criar(valor.Length == 50 ? TipoDocumento.NFSe : TipoDocumento.NFe, valor);
}
