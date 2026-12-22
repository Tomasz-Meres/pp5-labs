using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PcShop.Configurator.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222172845_InitialConfigurator : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "configurator");

        migrationBuilder.CreateTable(
            name: "ComputerSets",
            schema: "configurator",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                State = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ComputerSets", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SetComponents",
            schema: "configurator",
            columns: table => new
            {
                ComputerSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ComponentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Kind = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                PriceAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                PriceCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                PowerDrawWatts = table.Column<int>(type: "int", nullable: false),
                Socket = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                MemoryType = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SetComponents", x => new { x.ComputerSetId, x.Id });
                table.ForeignKey(
                    name: "FK_SetComponents_ComputerSets_ComputerSetId",
                    column: x => x.ComputerSetId,
                    principalSchema: "configurator",
                    principalTable: "ComputerSets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ComputerSets_CustomerId",
            schema: "configurator",
            table: "ComputerSets",
            column: "CustomerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SetComponents",
            schema: "configurator");

        migrationBuilder.DropTable(
            name: "ComputerSets",
            schema: "configurator");
    }
}
