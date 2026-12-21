using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class SeedDefaultMessageTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "MessageTriggers" ("Text", "FileName", "OriginalFileName")
                SELECT 'hauhau', 'hauhau.mp3', 'hauhau.mp3'
                WHERE NOT EXISTS (
                    SELECT 1 FROM "MessageTriggers" WHERE lower("Text") = 'hauhau');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """DELETE FROM "MessageTriggers" WHERE "FileName" = 'hauhau.mp3';""");
        }
    }
}
