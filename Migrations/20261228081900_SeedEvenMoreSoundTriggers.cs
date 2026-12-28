using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BingoOverlay.Migrations
{
    /// <inheritdoc />
    public partial class SeedEvenMoreSoundTriggers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var name in Names)
            {
                migrationBuilder.Sql(
                    $"""
                    INSERT INTO "MessageTriggers" ("Text", "FileName", "OriginalFileName")
                    SELECT '{name}', '{name}.mp3', '{name}.mp3'
                    WHERE NOT EXISTS (
                        SELECT 1 FROM "MessageTriggers" WHERE lower("Text") = '{name}');
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var name in Names)
            {
                migrationBuilder.Sql(
                    $"""DELETE FROM "MessageTriggers" WHERE "FileName" = '{name}.mp3';""");
            }
        }

        private static readonly string[] Names = ["aww", "knife", "ahh", "smessage", "marudzenie", "patrzto", "wystraszylemsie", "argumenty"];
    }
}
