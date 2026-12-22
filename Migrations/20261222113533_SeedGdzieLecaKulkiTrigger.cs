using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class SeedGdzieLecaKulkiTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "MessageTriggers" ("Text", "FileName", "OriginalFileName")
                SELECT 'gdzielecakulki', 'gdzielecakulki.mp3', 'gdzielecakulki.mp3'
                WHERE NOT EXISTS (
                    SELECT 1 FROM "MessageTriggers" WHERE lower("Text") = 'gdzielecakulki');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """DELETE FROM "MessageTriggers" WHERE "FileName" = 'gdzielecakulki.mp3';""");
        }
    }
}
