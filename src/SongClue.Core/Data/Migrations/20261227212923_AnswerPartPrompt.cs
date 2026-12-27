using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SongClue.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AnswerPartPrompt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Prompt",
                table: "AnswerParts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Prompt",
                table: "AnswerParts");
        }
    }
}
