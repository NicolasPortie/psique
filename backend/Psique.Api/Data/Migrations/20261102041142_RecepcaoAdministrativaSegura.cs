using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Psique.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecepcaoAdministrativaSegura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EnvioBloqueado",
                table: "MensagensWhatsApp",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "FinalidadeSaida",
                table: "MensagensWhatsApp",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "Legado");

            migrationBuilder.AddColumn<string>(
                name: "Visibilidade",
                table: "MensagensWhatsApp",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "OriginalReservado");

            migrationBuilder.AddColumn<string>(
                name: "Destino",
                table: "ConversasWhatsApp",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "Psicologo");

            migrationBuilder.AddColumn<string>(
                name: "EvidenciaValidacaoIdentidade",
                table: "ConversasWhatsApp",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentidadeContatosPacienteHash",
                table: "ConversasWhatsApp",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdentidadeTelefoneHash",
                table: "ConversasWhatsApp",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "IdentidadeUltimaAtividadeEm",
                table: "ConversasWhatsApp",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "IdentidadeValidadaEm",
                table: "ConversasWhatsApp",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdentidadeValidadaPorUsuarioId",
                table: "ConversasWhatsApp",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetodoValidacaoIdentidade",
                table: "ConversasWhatsApp",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResponsavelUsuarioId",
                table: "ConversasWhatsApp",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ConfiguracoesAssistente",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AutoatendimentoAtivo = table.Column<bool>(type: "bit", nullable: false),
                    RecepcaoHumanaAtiva = table.Column<bool>(type: "bit", nullable: false),
                    EquipeRecepcaoIds = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ComplementoBoasVindas = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HorariosRespostaHumana = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TiposAtendimentoIds = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Modalidades = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IaInterpretacaoAtiva = table.Column<bool>(type: "bit", nullable: false),
                    LimiteRequisicoesIa = table.Column<int>(type: "int", nullable: false),
                    AtualizadoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ContaPsicologoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracoesAssistente", x => x.Id);
                    table.UniqueConstraint("AK_ConfiguracoesAssistente_ContaPsicologoId_Id", x => new { x.ContaPsicologoId, x.Id });
                    table.ForeignKey(
                        name: "FK_ConfiguracoesAssistente_ContasPsicologo_ContaPsicologoId",
                        column: x => x.ContaPsicologoId,
                        principalTable: "ContasPsicologo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitacoesAtendimento",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversaWhatsAppId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Destino = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ResponsavelUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DestinoIndisponivel = table.Column<bool>(type: "bit", nullable: false),
                    CriadoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AssumidoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConcluidoEm = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ContaPsicologoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitacoesAtendimento", x => x.Id);
                    table.UniqueConstraint("AK_SolicitacoesAtendimento_ContaPsicologoId_Id", x => new { x.ContaPsicologoId, x.Id });
                    table.ForeignKey(
                        name: "FK_SolicitacoesAtendimento_ContasPsicologo_ContaPsicologoId",
                        column: x => x.ContaPsicologoId,
                        principalTable: "ContasPsicologo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitacoesAtendimento_ConversasWhatsApp_ContaPsicologoId_ConversaWhatsAppId",
                        columns: x => new { x.ContaPsicologoId, x.ConversaWhatsAppId },
                        principalTable: "ConversasWhatsApp",
                        principalColumns: new[] { "ContaPsicologoId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitacoesAtendimento_Usuarios_ContaPsicologoId_ResponsavelUsuarioId",
                        columns: x => new { x.ContaPsicologoId, x.ResponsavelUsuarioId },
                        principalTable: "Usuarios",
                        principalColumns: new[] { "ContaPsicologoId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConversasWhatsApp_ContaPsicologoId_IdentidadeValidadaPorUsuarioId",
                table: "ConversasWhatsApp",
                columns: new[] { "ContaPsicologoId", "IdentidadeValidadaPorUsuarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_ConversasWhatsApp_ContaPsicologoId_ResponsavelUsuarioId",
                table: "ConversasWhatsApp",
                columns: new[] { "ContaPsicologoId", "ResponsavelUsuarioId" });

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracoesAssistente_ContaPsicologoId",
                table: "ConfiguracoesAssistente",
                column: "ContaPsicologoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitacoesAtendimento_ContaPsicologoId",
                table: "SolicitacoesAtendimento",
                column: "ContaPsicologoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitacoesAtendimento_ContaPsicologoId_ConversaWhatsAppId",
                table: "SolicitacoesAtendimento",
                columns: new[] { "ContaPsicologoId", "ConversaWhatsAppId" },
                unique: true,
                filter: "[Estado] <> 'Concluido'");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitacoesAtendimento_ContaPsicologoId_ResponsavelUsuarioId",
                table: "SolicitacoesAtendimento",
                columns: new[] { "ContaPsicologoId", "ResponsavelUsuarioId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ConversasWhatsApp_Usuarios_ContaPsicologoId_IdentidadeValidadaPorUsuarioId",
                table: "ConversasWhatsApp",
                columns: new[] { "ContaPsicologoId", "IdentidadeValidadaPorUsuarioId" },
                principalTable: "Usuarios",
                principalColumns: new[] { "ContaPsicologoId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ConversasWhatsApp_Usuarios_ContaPsicologoId_ResponsavelUsuarioId",
                table: "ConversasWhatsApp",
                columns: new[] { "ContaPsicologoId", "ResponsavelUsuarioId" },
                principalTable: "Usuarios",
                principalColumns: new[] { "ContaPsicologoId", "Id" },
                onDelete: ReferentialAction.Restrict);
            // Corte de versão: nunca promover identidade inferida nem reenviar saída antiga.
            migrationBuilder.Sql("UPDATE MensagensWhatsApp SET Visibilidade = 'OriginalReservado', FinalidadeSaida = 'Legado', EnvioBloqueado = CASE WHEN Direcao = 'Saida' AND EnvioIniciadoEm IS NULL THEN 1 ELSE EnvioBloqueado END;");
            migrationBuilder.Sql("UPDATE ConversasWhatsApp SET Destino = 'Psicologo', PacienteId = NULL, IdentidadeValidadaEm = NULL, IdentidadeUltimaAtividadeEm = NULL, ResponsavelUsuarioId = NULL;");
            migrationBuilder.Sql("UPDATE SessoesBot SET Status = 'Finalizada', ExpiraEm = SYSDATETIMEOFFSET(), AtualizadoEm = SYSDATETIMEOFFSET() WHERE Status = 'Aberta';");
            migrationBuilder.Sql("INSERT INTO SolicitacoesAtendimento (Id, ContaPsicologoId, ConversaWhatsAppId, Destino, Estado, DestinoIndisponivel, CriadoEm) SELECT NEWID(), ContaPsicologoId, Id, 'Psicologo', 'Pendente', 0, SYSDATETIMEOFFSET() FROM ConversasWhatsApp WHERE AtendimentoHumanoNecessario = 1 OR Status = 'AtendimentoHumano';");
            migrationBuilder.Sql("INSERT INTO LogsAuditoria (Id, ContaPsicologoId, TipoAcao, Entidade, Descricao, CriadoEm) SELECT NEWID(), Id, 'CortePrivacidadeWhatsAppV2', 'ConversaWhatsApp', 'Política conservadora de mensagens aplicada; sessões antigas invalidadas.', SYSDATETIMEOFFSET() FROM ContasPsicologo;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("A política de sigilo das mensagens não pode ser revertida. Restaure uma cópia preservando as restrições de acesso.");
        }
    }
}
