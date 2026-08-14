using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SongClue.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AudioClips",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    BlobKey = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    DurationMs = table.Column<int>(type: "integer", nullable: true),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Artist = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    UploadedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AudioClips", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Seasons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Slug = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    GameCount = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    PrizeNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RegularArtistPoints = table.Column<int>(type: "integer", nullable: false),
                    RegularTitlePoints = table.Column<int>(type: "integer", nullable: false),
                    RegularAnswerPoints = table.Column<int>(type: "integer", nullable: false),
                    RegularFirstCorrectBonusPoints = table.Column<int>(type: "integer", nullable: false),
                    FinalArtistPoints = table.Column<int>(type: "integer", nullable: false),
                    FinalTitlePoints = table.Column<int>(type: "integer", nullable: false),
                    FinalAnswerPoints = table.Column<int>(type: "integer", nullable: false),
                    FinalFirstCorrectBonusPoints = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Seasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Venues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    City = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Venues", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Teams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Color = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Teams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Teams_Seasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "Seasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AnswerParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    Text = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Points = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnswerParts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BonusAnswers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Points = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BonusAnswers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Games",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    VenueId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScheduledFor = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    IsDemo = table.Column<bool>(type: "boolean", nullable: false),
                    CurrentQuestionId = table.Column<Guid>(type: "uuid", nullable: true),
                    DisplayScene = table.Column<int>(type: "integer", nullable: false),
                    StateVersion = table.Column<int>(type: "integer", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DisplayToken = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Games", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Games_Seasons_SeasonId",
                        column: x => x.SeasonId,
                        principalTable: "Seasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Games_Venues_VenueId",
                        column: x => x.VenueId,
                        principalTable: "Venues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "GameTeams",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlayerCount = table.Column<int>(type: "integer", nullable: false),
                    JoinedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RegistrationOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameTeams", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameTeams_Games_GameId",
                        column: x => x.GameId,
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GameTeams_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Rounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId = table.Column<Guid>(type: "uuid", nullable: false),
                    Half = table.Column<int>(type: "integer", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    Theme = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RevealThemeUpFront = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Rounds_Games_GameId",
                        column: x => x.GameId,
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Questions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoundId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Prompt = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ArtistAnswer = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    TitleAnswer = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    AnswerText = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    HostNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ArtistPoints = table.Column<int>(type: "integer", nullable: false),
                    TitlePoints = table.Column<int>(type: "integer", nullable: false),
                    AnswerPoints = table.Column<int>(type: "integer", nullable: false),
                    AllowsFirstCorrectBonus = table.Column<bool>(type: "boolean", nullable: false),
                    FirstCorrectBonusPoints = table.Column<int>(type: "integer", nullable: false),
                    AudioClipId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClipStartMs = table.Column<int>(type: "integer", nullable: true),
                    ClipEndMs = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Questions_AudioClips_AudioClipId",
                        column: x => x.AudioClipId,
                        principalTable: "AudioClips",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Questions_Rounds_RoundId",
                        column: x => x.RoundId,
                        principalTable: "Rounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Responses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionId = table.Column<Guid>(type: "uuid", nullable: false),
                    GameTeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    GotArtist = table.Column<bool>(type: "boolean", nullable: false),
                    GotTitle = table.Column<bool>(type: "boolean", nullable: false),
                    AnswerPointsAwarded = table.Column<int>(type: "integer", nullable: false),
                    BonusPointsAwarded = table.Column<int>(type: "integer", nullable: false),
                    IsFirstCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    NotSubmitted = table.Column<bool>(type: "boolean", nullable: false),
                    ScoredSequence = table.Column<int>(type: "integer", nullable: false),
                    ScoredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Responses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Responses_GameTeams_GameTeamId",
                        column: x => x.GameTeamId,
                        principalTable: "GameTeams",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Responses_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ResponseParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ResponseId = table.Column<Guid>(type: "uuid", nullable: false),
                    AnswerPartId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsCorrect = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResponseParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResponseParts_AnswerParts_AnswerPartId",
                        column: x => x.AnswerPartId,
                        principalTable: "AnswerParts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ResponseParts_Responses_ResponseId",
                        column: x => x.ResponseId,
                        principalTable: "Responses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnswerParts_QuestionId_Ordinal",
                table: "AnswerParts",
                columns: new[] { "QuestionId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AudioClips_BlobKey",
                table: "AudioClips",
                column: "BlobKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BonusAnswers_QuestionId",
                table: "BonusAnswers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_CurrentQuestionId",
                table: "Games",
                column: "CurrentQuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_DisplayToken",
                table: "Games",
                column: "DisplayToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Games_SeasonId_ScheduledFor",
                table: "Games",
                columns: new[] { "SeasonId", "ScheduledFor" });

            migrationBuilder.CreateIndex(
                name: "IX_Games_VenueId",
                table: "Games",
                column: "VenueId");

            migrationBuilder.CreateIndex(
                name: "IX_GameTeams_GameId_TeamId",
                table: "GameTeams",
                columns: new[] { "GameId", "TeamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameTeams_TeamId",
                table: "GameTeams",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_AudioClipId",
                table: "Questions",
                column: "AudioClipId");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_RoundId_Ordinal",
                table: "Questions",
                columns: new[] { "RoundId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResponseParts_AnswerPartId",
                table: "ResponseParts",
                column: "AnswerPartId");

            migrationBuilder.CreateIndex(
                name: "IX_ResponseParts_ResponseId_AnswerPartId",
                table: "ResponseParts",
                columns: new[] { "ResponseId", "AnswerPartId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Responses_GameTeamId",
                table: "Responses",
                column: "GameTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_Responses_QuestionId_GameTeamId",
                table: "Responses",
                columns: new[] { "QuestionId", "GameTeamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Responses_QuestionId_ScoredSequence",
                table: "Responses",
                columns: new[] { "QuestionId", "ScoredSequence" });

            migrationBuilder.CreateIndex(
                name: "IX_Rounds_GameId_Half_Ordinal",
                table: "Rounds",
                columns: new[] { "GameId", "Half", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Seasons_Slug",
                table: "Seasons",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teams_SeasonId_NormalizedName",
                table: "Teams",
                columns: new[] { "SeasonId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Venues_Name",
                table: "Venues",
                column: "Name");

            migrationBuilder.AddForeignKey(
                name: "FK_AnswerParts_Questions_QuestionId",
                table: "AnswerParts",
                column: "QuestionId",
                principalTable: "Questions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BonusAnswers_Questions_QuestionId",
                table: "BonusAnswers",
                column: "QuestionId",
                principalTable: "Questions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Games_Questions_CurrentQuestionId",
                table: "Games",
                column: "CurrentQuestionId",
                principalTable: "Questions",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Games_Questions_CurrentQuestionId",
                table: "Games");

            migrationBuilder.DropTable(
                name: "BonusAnswers");

            migrationBuilder.DropTable(
                name: "ResponseParts");

            migrationBuilder.DropTable(
                name: "AnswerParts");

            migrationBuilder.DropTable(
                name: "Responses");

            migrationBuilder.DropTable(
                name: "GameTeams");

            migrationBuilder.DropTable(
                name: "Teams");

            migrationBuilder.DropTable(
                name: "Questions");

            migrationBuilder.DropTable(
                name: "AudioClips");

            migrationBuilder.DropTable(
                name: "Rounds");

            migrationBuilder.DropTable(
                name: "Games");

            migrationBuilder.DropTable(
                name: "Seasons");

            migrationBuilder.DropTable(
                name: "Venues");
        }
    }
}
