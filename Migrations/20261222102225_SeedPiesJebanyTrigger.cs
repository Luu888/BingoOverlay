using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class SeedPiesJebanyTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "MessageTriggers" ("Text", "FileName", "OriginalFileName")
                SELECT 'piesjebany', 'piesjebany.mp3', 'piesjebany.mp3'
                WHERE NOT EXISTS (
                    SELECT 1 FROM "MessageTriggers" WHERE lower("Text") = 'piesjebany');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """DELETE FROM "MessageTriggers" WHERE "FileName" = 'piesjebany.mp3';""");
        }
    }
}
