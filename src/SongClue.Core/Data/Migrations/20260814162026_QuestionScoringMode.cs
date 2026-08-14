using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SongClue.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class QuestionScoringMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ScoringMode",
                table: "Questions",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScoringMode",
                table: "Questions");
        }
    }
}
