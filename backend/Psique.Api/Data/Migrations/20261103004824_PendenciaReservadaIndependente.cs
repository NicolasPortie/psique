using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Psique.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PendenciaReservadaIndependente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PendenciaReservadaEm",
                table: "ConversasWhatsApp",
                type: "datetimeoffset",
                nullable: true);

            // Originais legados continuam descobertos mesmo após encaminhamento ou conclusão administrativa.
            migrationBuilder.Sql("""
                UPDATE c SET PendenciaReservadaEm = reservadas.UltimaMensagemEm
                FROM ConversasWhatsApp c
                CROSS APPLY (
                    SELECT MAX(m.CriadoEm) AS UltimaMensagemEm FROM MensagensWhatsApp m
                    WHERE m.ContaPsicologoId = c.ContaPsicologoId AND m.ConversaWhatsAppId = c.Id
                      AND m.Visibilidade = 'OriginalReservado'
                ) reservadas
                WHERE reservadas.UltimaMensagemEm IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PendenciaReservadaEm",
                table: "ConversasWhatsApp");
        }
    }
}
