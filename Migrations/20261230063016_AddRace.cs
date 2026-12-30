using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class AddRace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Races",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FinishedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Races", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RaceSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    JoinCommand = table.Column<string>(type: "TEXT", nullable: false),
                    BoostCommand = table.Column<string>(type: "TEXT", nullable: false),
                    BoostEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    BoostCooldownSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    CooldownMinutes = table.Column<int>(type: "INTEGER", nullable: false),
                    StartSubscribers = table.Column<bool>(type: "INTEGER", nullable: false),
                    StartVips = table.Column<bool>(type: "INTEGER", nullable: false),
                    StartModerators = table.Column<bool>(type: "INTEGER", nullable: false),
                    JoinSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    RaceSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    MaxRacers = table.Column<int>(type: "INTEGER", nullable: false),
                    AnnounceInChat = table.Column<bool>(type: "INTEGER", nullable: false),
                    TrackColor = table.Column<string>(type: "TEXT", nullable: false),
                    StripeColor = table.Column<string>(type: "TEXT", nullable: false),
                    TextColor = table.Column<string>(type: "TEXT", nullable: false),
                    AccentColor = table.Column<string>(type: "TEXT", nullable: false),
                    Width = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaceSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RaceParticipants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RaceId = table.Column<int>(type: "INTEGER", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Place = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaceParticipants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RaceParticipants_Races_RaceId",
                        column: x => x.RaceId,
                        principalTable: "Races",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RaceParticipants_RaceId",
                table: "RaceParticipants",
                column: "RaceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RaceParticipants");

            migrationBuilder.DropTable(
                name: "RaceSettings");

            migrationBuilder.DropTable(
                name: "Races");
        }
    }
}
