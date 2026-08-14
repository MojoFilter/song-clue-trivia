using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SongClue.Core.Data.Migrations
{
    /// <summary>
    /// Moves the venue from the game to the season: a season runs at one venue, and several
    /// seasons run concurrently at different venues.
    /// </summary>
    /// <remarks>
    /// Hand-ordered. The scaffolded version dropped <c>Games.VenueId</c> before adding
    /// <c>Seasons.VenueId</c>, which would have thrown away every existing venue assignment —
    /// hence the explicit add / backfill / drop sequence below.
    /// </remarks>
    public partial class SeasonBelongsToVenue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Add the new column first, so there is somewhere to copy to.
            migrationBuilder.AddColumn<Guid>(
                name: "VenueId",
                table: "Seasons",
                type: "uuid",
                nullable: true);

            // 2. Carry each season's venue over from its games. Under the old model a season could
            //    in principle span venues; the earliest dated game wins, and any season that
            //    genuinely spanned two venues needs splitting by hand afterwards.
            migrationBuilder.Sql("""
                UPDATE "Seasons" s
                SET "VenueId" = (
                    SELECT g."VenueId"
                    FROM "Games" g
                    WHERE g."SeasonId" = s."Id" AND g."VenueId" IS NOT NULL
                    ORDER BY g."ScheduledFor"
                    LIMIT 1
                );
                """);

            // 3. Only now is it safe to drop the old column.
            migrationBuilder.DropForeignKey(
                name: "FK_Games_Venues_VenueId",
                table: "Games");

            migrationBuilder.DropIndex(
                name: "IX_Games_VenueId",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "VenueId",
                table: "Games");

            migrationBuilder.CreateIndex(
                name: "IX_Seasons_VenueId_IsActive",
                table: "Seasons",
                columns: new[] { "VenueId", "IsActive" });

            migrationBuilder.AddForeignKey(
                name: "FK_Seasons_Venues_VenueId",
                table: "Seasons",
                column: "VenueId",
                principalTable: "Venues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "VenueId",
                table: "Games",
                type: "uuid",
                nullable: true);

            // Push the season's venue back down onto each of its games before losing it.
            migrationBuilder.Sql("""
                UPDATE "Games" g
                SET "VenueId" = s."VenueId"
                FROM "Seasons" s
                WHERE s."Id" = g."SeasonId";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Seasons_Venues_VenueId",
                table: "Seasons");

            migrationBuilder.DropIndex(
                name: "IX_Seasons_VenueId_IsActive",
                table: "Seasons");

            migrationBuilder.DropColumn(
                name: "VenueId",
                table: "Seasons");

            migrationBuilder.CreateIndex(
                name: "IX_Games_VenueId",
                table: "Games",
                column: "VenueId");

            migrationBuilder.AddForeignKey(
                name: "FK_Games_Venues_VenueId",
                table: "Games",
                column: "VenueId",
                principalTable: "Venues",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
