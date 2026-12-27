using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Core.Entities;

namespace SongClue.Core.Tests;

public class EntityTrackingTests
{
    private static SongClueDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<SongClueDbContext>()
            .UseNpgsql("Host=localhost;Database=songclue_test;Username=postgres;Password=postgres")
            .Options;

        return new SongClueDbContext(options);
    }

    [Fact]
    public void Adding_a_new_ResponsePart_explicitly_to_the_DbSet_tracks_it_as_Added()
    {
        using var db = CreateContext();

        var response = new Response
        {
            QuestionId = Guid.CreateVersion7(),
            GameTeamId = Guid.CreateVersion7(),
            ScoredSequence = 1,
        };

        db.Attach(response);
        Assert.Equal(EntityState.Unchanged, db.Entry(response).State);

        var part = new ResponsePart
        {
            ResponseId = response.Id,
            AnswerPartId = Guid.CreateVersion7(),
            IsCorrect = true,
        };

        response.ResponseParts.Add(part);
        db.ResponseParts.Add(part);

        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(part).State);
    }

    [Fact]
    public void Adding_a_new_AnswerPart_explicitly_to_the_DbSet_tracks_it_as_Added()
    {
        using var db = CreateContext();

        var question = new Question
        {
            RoundId = Guid.CreateVersion7(),
            Ordinal = 1,
            Prompt = "Name both lovers.",
        };

        db.Attach(question);
        Assert.Equal(EntityState.Unchanged, db.Entry(question).State);

        var part = new AnswerPart
        {
            QuestionId = question.Id,
            Ordinal = 1,
            Text = "Romeo",
            Points = 4,
        };

        question.AnswerParts.Add(part);
        db.AnswerParts.Add(part);

        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(part).State);
    }

    [Fact]
    public void Model_has_no_pending_ef_migrations()
    {
        using var db = CreateContext();

        Assert.False(db.Database.HasPendingModelChanges());
    }
}
