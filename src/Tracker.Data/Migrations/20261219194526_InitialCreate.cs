using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Tracker.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Replays",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Format = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UploadTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: true),
                    Winner = table.Column<int>(type: "integer", nullable: true),
                    ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Replays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StatsMonths",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Format = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Month = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    Cutoff = table.Column<int>(type: "integer", nullable: false),
                    Battles = table.Column<long>(type: "bigint", nullable: false),
                    ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StatsMonths", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReplayTeams",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReplayId = table.Column<string>(type: "character varying(128)", nullable: false),
                    Format = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PlayedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Side = table.Column<int>(type: "integer", nullable: false),
                    Player = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: true),
                    Won = table.Column<bool>(type: "boolean", nullable: true),
                    TeamKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Species = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReplayTeams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReplayTeams_Replays_ReplayId",
                        column: x => x.ReplayId,
                        principalTable: "Replays",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PokemonUsage",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    StatsMonthId = table.Column<int>(type: "integer", nullable: false),
                    Pokemon = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PokemonId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Rank = table.Column<int>(type: "integer", nullable: false),
                    Usage = table.Column<double>(type: "double precision", nullable: false),
                    RawCount = table.Column<long>(type: "bigint", nullable: false),
                    Abilities = table.Column<string>(type: "jsonb", nullable: false),
                    Items = table.Column<string>(type: "jsonb", nullable: false),
                    Moves = table.Column<string>(type: "jsonb", nullable: false),
                    Spreads = table.Column<string>(type: "jsonb", nullable: false),
                    TeraTypes = table.Column<string>(type: "jsonb", nullable: false),
                    Teammates = table.Column<string>(type: "jsonb", nullable: false),
                    Counters = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PokemonUsage", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PokemonUsage_StatsMonths_StatsMonthId",
                        column: x => x.StatsMonthId,
                        principalTable: "StatsMonths",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PokemonUsage_StatsMonthId_PokemonId",
                table: "PokemonUsage",
                columns: new[] { "StatsMonthId", "PokemonId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PokemonUsage_StatsMonthId_Rank",
                table: "PokemonUsage",
                columns: new[] { "StatsMonthId", "Rank" });

            migrationBuilder.CreateIndex(
                name: "IX_Replays_Format_UploadTime",
                table: "Replays",
                columns: new[] { "Format", "UploadTime" });

            migrationBuilder.CreateIndex(
                name: "IX_ReplayTeams_Format_PlayedAt",
                table: "ReplayTeams",
                columns: new[] { "Format", "PlayedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ReplayTeams_Format_TeamKey",
                table: "ReplayTeams",
                columns: new[] { "Format", "TeamKey" });

            migrationBuilder.CreateIndex(
                name: "IX_ReplayTeams_ReplayId",
                table: "ReplayTeams",
                column: "ReplayId");

            migrationBuilder.CreateIndex(
                name: "IX_StatsMonths_Format_Month_Cutoff",
                table: "StatsMonths",
                columns: new[] { "Format", "Month", "Cutoff" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PokemonUsage");

            migrationBuilder.DropTable(
                name: "ReplayTeams");

            migrationBuilder.DropTable(
                name: "StatsMonths");

            migrationBuilder.DropTable(
                name: "Replays");
        }
    }
}
