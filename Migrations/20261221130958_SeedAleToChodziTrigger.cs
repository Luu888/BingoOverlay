using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class SeedAleToChodziTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "MessageTriggers" ("Text", "FileName", "OriginalFileName")
                SELECT 'aletochodzi', 'aletochodzi.mp3', 'aletochodzi.mp3'
                WHERE NOT EXISTS (
                    SELECT 1 FROM "MessageTriggers" WHERE lower("Text") = 'aletochodzi');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """DELETE FROM "MessageTriggers" WHERE "FileName" = 'aletochodzi.mp3';""");
        }
    }
}
