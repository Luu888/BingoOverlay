using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class AddLotteryAppearance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LotteryAppearance",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TicketColor = table.Column<string>(type: "TEXT", nullable: false),
                    TicketColorEnd = table.Column<string>(type: "TEXT", nullable: false),
                    WinnerColor = table.Column<string>(type: "TEXT", nullable: false),
                    WinnerColorEnd = table.Column<string>(type: "TEXT", nullable: false),
                    TextColor = table.Column<string>(type: "TEXT", nullable: false),
                    StubColor = table.Column<string>(type: "TEXT", nullable: false),
                    StubOpacity = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotteryAppearance", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LotteryAppearance");
        }
    }
}
