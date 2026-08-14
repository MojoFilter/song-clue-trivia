namespace SongClue.Core.Entities;

/// <summary>
/// Metadata for a clue song held by an <c>IClipStore</c>. The entity exists now so attaching
/// audio later is additive rather than a migration of live data, but nothing in the app
/// requires it: if the host plays clues from his own phone, no clips are ever created.
/// </summary>
public class AudioClip
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    /// <summary>Opaque key resolved by the configured clip store, not a filesystem path.</summary>
    public string BlobKey { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public int? DurationMs { get; set; }

    /// <summary>Tag data, kept for the host's own library search. Not the scored answer.</summary>
    public string? Title { get; set; }

    public string? Artist { get; set; }

    public DateTimeOffset UploadedAtUtc { get; set; }
}
