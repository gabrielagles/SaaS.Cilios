using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Cilios.Migrations
{
    /// <inheritdoc />
    public partial class HorarioPorProfissional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HorarioProprio",
                table: "Profissionais",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ProfissionalId",
                table: "HorariosFuncionamento",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProfissionalId",
                table: "Bloqueios",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_HorariosFuncionamento_ProfissionalId",
                table: "HorariosFuncionamento",
                column: "ProfissionalId");

            migrationBuilder.CreateIndex(
                name: "IX_Bloqueios_ProfissionalId",
                table: "Bloqueios",
                column: "ProfissionalId");

            migrationBuilder.AddForeignKey(
                name: "FK_Bloqueios_Profissionais_ProfissionalId",
                table: "Bloqueios",
                column: "ProfissionalId",
                principalTable: "Profissionais",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_HorariosFuncionamento_Profissionais_ProfissionalId",
                table: "HorariosFuncionamento",
                column: "ProfissionalId",
                principalTable: "Profissionais",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bloqueios_Profissionais_ProfissionalId",
                table: "Bloqueios");

            migrationBuilder.DropForeignKey(
                name: "FK_HorariosFuncionamento_Profissionais_ProfissionalId",
                table: "HorariosFuncionamento");

            migrationBuilder.DropIndex(
                name: "IX_HorariosFuncionamento_ProfissionalId",
                table: "HorariosFuncionamento");

            migrationBuilder.DropIndex(
                name: "IX_Bloqueios_ProfissionalId",
                table: "Bloqueios");

            migrationBuilder.DropColumn(
                name: "HorarioProprio",
                table: "Profissionais");

            migrationBuilder.DropColumn(
                name: "ProfissionalId",
                table: "HorariosFuncionamento");

            migrationBuilder.DropColumn(
                name: "ProfissionalId",
                table: "Bloqueios");
        }
    }
}
