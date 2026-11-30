using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaaS.Cilios.Migrations
{
    /// <inheritdoc />
    public partial class ContaSenhaEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EmailContato",
                table: "ConfiguracoesConta",
                type: "varchar(150)",
                maxLength: 150,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateTime>(
                name: "ResetTokenExpiraEm",
                table: "ConfiguracoesConta",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResetTokenHash",
                table: "ConfiguracoesConta",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "SenhaHash",
                table: "ConfiguracoesConta",
                type: "varchar(200)",
                maxLength: 200,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailContato",
                table: "ConfiguracoesConta");

            migrationBuilder.DropColumn(
                name: "ResetTokenExpiraEm",
                table: "ConfiguracoesConta");

            migrationBuilder.DropColumn(
                name: "ResetTokenHash",
                table: "ConfiguracoesConta");

            migrationBuilder.DropColumn(
                name: "SenhaHash",
                table: "ConfiguracoesConta");
        }
    }
}
