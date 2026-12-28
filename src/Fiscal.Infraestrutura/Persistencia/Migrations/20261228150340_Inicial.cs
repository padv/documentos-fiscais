using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fiscal.Infraestrutura.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Documentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Tipo = table.Column<int>(type: "INTEGER", nullable: false),
                    Chave = table.Column<byte[]>(type: "BLOB", nullable: false),
                    Numero = table.Column<string>(type: "TEXT", nullable: false),
                    Serie = table.Column<string>(type: "TEXT", nullable: true),
                    DataEmissao = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Emitente_Documento = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Emitente_Nome = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Emitente_Uf = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    Destinatario_Documento = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Destinatario_Nome = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Destinatario_Uf = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    ValorTotal = table.Column<decimal>(type: "TEXT", nullable: false),
                    Xml = table.Column<byte[]>(type: "BLOB", nullable: false),
                    HashXml = table.Column<string>(type: "TEXT", nullable: false),
                    Situacao = table.Column<int>(type: "INTEGER", nullable: false),
                    Observacao = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    RecebidoEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ExcluidoEm = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Versao = table.Column<int>(type: "INTEGER", nullable: false),
                    ChaveHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    EmitenteHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documentos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Outbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Tipo = table.Column<string>(type: "TEXT", nullable: false),
                    Conteudo = table.Column<string>(type: "TEXT", nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Outbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ResumosMensais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Emitente = table.Column<byte[]>(type: "BLOB", nullable: false),
                    NomeEmitente = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Ano = table.Column<int>(type: "INTEGER", nullable: false),
                    Mes = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantidade = table.Column<int>(type: "INTEGER", nullable: false),
                    ValorTotal = table.Column<decimal>(type: "TEXT", nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EmitenteHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResumosMensais", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_ChaveHash",
                table: "Documentos",
                column: "ChaveHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_DataEmissao_Id",
                table: "Documentos",
                columns: new[] { "DataEmissao", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_EmitenteHash_DataEmissao",
                table: "Documentos",
                columns: new[] { "EmitenteHash", "DataEmissao" });

            migrationBuilder.CreateIndex(
                name: "IX_ResumosMensais_Ano_Mes_EmitenteHash",
                table: "ResumosMensais",
                columns: new[] { "Ano", "Mes", "EmitenteHash" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Documentos");

            migrationBuilder.DropTable(
                name: "Outbox");

            migrationBuilder.DropTable(
                name: "ResumosMensais");
        }
    }
}
