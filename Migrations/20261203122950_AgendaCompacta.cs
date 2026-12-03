using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Cilios.Migrations
{
    /// <inheritdoc />
    public partial class AgendaCompacta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AgendaCompacta",
                table: "ConfiguracoesAgenda",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "AgendaCompactaMaxMin",
                table: "ConfiguracoesAgenda",
                type: "int",
                nullable: false,
                defaultValue: 120);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AgendaCompacta",
                table: "ConfiguracoesAgenda");

            migrationBuilder.DropColumn(
                name: "AgendaCompactaMaxMin",
                table: "ConfiguracoesAgenda");
        }
    }
}
