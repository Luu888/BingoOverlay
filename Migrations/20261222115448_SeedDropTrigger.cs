using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class SeedDropTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "MessageTriggers" ("Text", "FileName", "OriginalFileName")
                SELECT 'drop', 'drop.mp3', 'drop.mp3'
                WHERE NOT EXISTS (
                    SELECT 1 FROM "MessageTriggers" WHERE lower("Text") = 'drop');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """DELETE FROM "MessageTriggers" WHERE "FileName" = 'drop.mp3';""");
        }
    }
}
