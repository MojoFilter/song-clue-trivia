using Microsoft.EntityFrameworkCore;
using SongClue.Core.Entities;

namespace SongClue.Core.Data;

public class SongClueDbContext(DbContextOptions<SongClueDbContext> options) : DbContext(options)
{
    public DbSet<Season> Seasons => Set<Season>();

    public DbSet<Venue> Venues => Set<Venue>();

    public DbSet<Game> Games => Set<Game>();

    public DbSet<Round> Rounds => Set<Round>();

    public DbSet<Question> Questions => Set<Question>();

    public DbSet<AnswerPart> AnswerParts => Set<AnswerPart>();

    public DbSet<BonusAnswer> BonusAnswers => Set<BonusAnswer>();

    public DbSet<Team> Teams => Set<Team>();

    public DbSet<GameTeam> GameTeams => Set<GameTeam>();

    public DbSet<Response> Responses => Set<Response>();

    public DbSet<ResponsePart> ResponseParts => Set<ResponsePart>();

    public DbSet<AudioClip> AudioClips => Set<AudioClip>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        base.ConfigureConventions(builder);

        // Covers both DateTimeOffset and DateTimeOffset?. See the converter for why this is a
        // convention rather than a fix at each call site.
        builder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        ConfigureSeason(b);
        ConfigureVenue(b);
        ConfigureTeam(b);
        ConfigureGame(b);
        ConfigureRound(b);
        ConfigureQuestion(b);
        ConfigureGameTeam(b);
        ConfigureResponse(b);
        ConfigureAudioClip(b);
    }

    private static void ConfigureSeason(ModelBuilder b) => b.Entity<Season>(e =>
    {
        e.Property(s => s.Name).HasMaxLength(120).IsRequired();
        e.Property(s => s.Slug).HasMaxLength(80).IsRequired();
        e.Property(s => s.PrizeNotes).HasMaxLength(2000);

        // Slugs address the public leaderboard, so collisions must be impossible.
        e.HasIndex(s => s.Slug).IsUnique();

        // Several seasons run at once across venues, so this is the main lookup.
        e.HasIndex(s => new { s.VenueId, s.IsActive });

        // Restrict: a venue with seasons behind it holds real results. Renaming or retiring it is
        // an explicit decision, not a side effect of deleting a row.
        e.HasOne(s => s.Venue)
            .WithMany(v => v.Seasons)
            .HasForeignKey(s => s.VenueId)
            .OnDelete(DeleteBehavior.Restrict);

        // Owned rather than JSON: point defaults are small, fixed, and worth having as
        // real columns so they can be inspected and migrated like anything else.
        e.OwnsOne(s => s.RegularDefaults, o =>
        {
            o.Property(t => t.ArtistPoints).HasColumnName("RegularArtistPoints");
            o.Property(t => t.TitlePoints).HasColumnName("RegularTitlePoints");
            o.Property(t => t.AnswerPoints).HasColumnName("RegularAnswerPoints");
            o.Property(t => t.FirstCorrectBonusPoints).HasColumnName("RegularFirstCorrectBonusPoints");
        });
        e.Navigation(s => s.RegularDefaults).IsRequired();

        e.OwnsOne(s => s.FinalDefaults, o =>
        {
            o.Property(t => t.ArtistPoints).HasColumnName("FinalArtistPoints");
            o.Property(t => t.TitlePoints).HasColumnName("FinalTitlePoints");
            o.Property(t => t.AnswerPoints).HasColumnName("FinalAnswerPoints");
            o.Property(t => t.FirstCorrectBonusPoints).HasColumnName("FinalFirstCorrectBonusPoints");
        });
        e.Navigation(s => s.FinalDefaults).IsRequired();
    });

    private static void ConfigureVenue(ModelBuilder b) => b.Entity<Venue>(e =>
    {
        e.Property(v => v.Name).HasMaxLength(160).IsRequired();
        e.Property(v => v.City).HasMaxLength(120);
        e.Property(v => v.Notes).HasMaxLength(4000);
        e.HasIndex(v => v.Name);
    });

    private static void ConfigureTeam(ModelBuilder b) => b.Entity<Team>(e =>
    {
        e.Property(t => t.Name).HasMaxLength(120).IsRequired();
        e.Property(t => t.NormalizedName).HasMaxLength(120).IsRequired();
        e.Property(t => t.Color).HasMaxLength(32);
        e.Property(t => t.Notes).HasMaxLength(2000);

        // The invariant that keeps a returning team's season points from splitting in two.
        e.HasIndex(t => new { t.SeasonId, t.NormalizedName }).IsUnique();

        e.HasOne(t => t.Season)
            .WithMany(s => s.Teams)
            .HasForeignKey(t => t.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);
    });

    private static void ConfigureGame(ModelBuilder b) => b.Entity<Game>(e =>
    {
        e.Property(g => g.DisplayToken).HasMaxLength(64).IsRequired();
        e.HasIndex(g => g.DisplayToken).IsUnique();
        e.HasIndex(g => new { g.SeasonId, g.ScheduledFor });

        e.HasOne(g => g.Season)
            .WithMany(s => s.Games)
            .HasForeignKey(g => g.SeasonId)
            .OnDelete(DeleteBehavior.Cascade);

        // No venue relationship here: Game.Venue reads through to Season.Venue and is NotMapped.

        // A live-state pointer, not ownership. NoAction avoids a second cascade path into
        // Question, which Postgres would reject; deleting the game removes the row anyway.
        e.HasOne(g => g.CurrentQuestion)
            .WithMany()
            .HasForeignKey(g => g.CurrentQuestionId)
            .OnDelete(DeleteBehavior.NoAction);
    });

    private static void ConfigureRound(ModelBuilder b) => b.Entity<Round>(e =>
    {
        e.Property(r => r.Theme).HasMaxLength(200).IsRequired();
        e.HasIndex(r => new { r.GameId, r.Half, r.Ordinal }).IsUnique();

        e.HasOne(r => r.Game)
            .WithMany(g => g.Rounds)
            .HasForeignKey(r => r.GameId)
            .OnDelete(DeleteBehavior.Cascade);
    });

    private static void ConfigureQuestion(ModelBuilder b)
    {
        b.Entity<Question>(e =>
        {
            e.Property(q => q.Prompt).HasMaxLength(2000).IsRequired();
            e.Property(q => q.ArtistAnswer).HasMaxLength(300);
            e.Property(q => q.TitleAnswer).HasMaxLength(300);
            e.Property(q => q.AnswerText).HasMaxLength(2000);
            e.Property(q => q.HostNotes).HasMaxLength(2000);

            e.HasIndex(q => new { q.RoundId, q.Ordinal }).IsUnique();

            e.HasOne(q => q.Round)
                .WithMany(r => r.Questions)
                .HasForeignKey(q => q.RoundId)
                .OnDelete(DeleteBehavior.Cascade);

            // Clips are a shared library: detaching one must never delete the question.
            e.HasOne(q => q.AudioClip)
                .WithMany()
                .HasForeignKey(q => q.AudioClipId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<AnswerPart>(e =>
        {
            e.Property(p => p.Prompt).HasMaxLength(500);
            e.Property(p => p.Text).HasMaxLength(500).IsRequired();
            e.HasIndex(p => new { p.QuestionId, p.Ordinal }).IsUnique();

            e.HasOne(p => p.Question)
                .WithMany(q => q.AnswerParts)
                .HasForeignKey(p => p.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<BonusAnswer>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(500).IsRequired();

            e.HasOne(x => x.Question)
                .WithMany(q => q.BonusAnswers)
                .HasForeignKey(x => x.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureGameTeam(ModelBuilder b) => b.Entity<GameTeam>(e =>
    {
        // One registration per team per night.
        e.HasIndex(gt => new { gt.GameId, gt.TeamId }).IsUnique();

        e.HasOne(gt => gt.Game)
            .WithMany(g => g.GameTeams)
            .HasForeignKey(gt => gt.GameId)
            .OnDelete(DeleteBehavior.Cascade);

        // Restrict, not cascade: deleting a season team that already played would silently
        // rewrite history. The admin UI must merge or rename instead.
        e.HasOne(gt => gt.Team)
            .WithMany(t => t.GameTeams)
            .HasForeignKey(gt => gt.TeamId)
            .OnDelete(DeleteBehavior.Restrict);
    });

    private static void ConfigureResponse(ModelBuilder b)
    {
        b.Entity<Response>(e =>
        {
            // One response per team per question — the host edits it rather than adding another.
            e.HasIndex(r => new { r.QuestionId, r.GameTeamId }).IsUnique();

            // Not unique: a duplicate sequence must never fail a tap mid-game. Ordering
            // falls back to ScoredAtUtc, so a collision costs nothing.
            e.HasIndex(r => new { r.QuestionId, r.ScoredSequence });

            e.HasOne(r => r.Question)
                .WithMany(q => q.Responses)
                .HasForeignKey(r => r.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(r => r.GameTeam)
                .WithMany(gt => gt.Responses)
                .HasForeignKey(r => r.GameTeamId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ResponsePart>(e =>
        {
            e.HasIndex(rp => new { rp.ResponseId, rp.AnswerPartId }).IsUnique();

            e.HasOne(rp => rp.Response)
                .WithMany(r => r.ResponseParts)
                .HasForeignKey(rp => rp.ResponseId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(rp => rp.AnswerPart)
                .WithMany(p => p.ResponseParts)
                .HasForeignKey(rp => rp.AnswerPartId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }

    private static void ConfigureAudioClip(ModelBuilder b) => b.Entity<AudioClip>(e =>
    {
        e.Property(c => c.FileName).HasMaxLength(400).IsRequired();
        e.Property(c => c.ContentType).HasMaxLength(120).IsRequired();
        e.Property(c => c.BlobKey).HasMaxLength(400).IsRequired();
        e.Property(c => c.Title).HasMaxLength(300);
        e.Property(c => c.Artist).HasMaxLength(300);
        e.HasIndex(c => c.BlobKey).IsUnique();
    });
}
