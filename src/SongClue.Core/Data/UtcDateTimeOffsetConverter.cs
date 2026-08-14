using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SongClue.Core.Data;

/// <summary>
/// Normalises every <see cref="DateTimeOffset"/> to UTC on the way to the database.
/// </summary>
/// <remarks>
/// PostgreSQL's <c>timestamp with time zone</c> stores an instant, not an offset, so Npgsql
/// rejects any value whose offset isn't zero. Applied as a convention rather than fixed at each
/// call site because otherwise every future <c>DateTimeOffset.Now</c> — or any game time typed in
/// by the host in Eastern time — becomes a runtime failure waiting to happen.
///
/// The instant is preserved exactly; only the offset representation is dropped. Display code
/// converts back with <c>ToLocalTime()</c>.
/// </remarks>
public sealed class UtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
{
    public UtcDateTimeOffsetConverter()
        : base(
            toDatabase => toDatabase.ToUniversalTime(),
            fromDatabase => fromDatabase.ToUniversalTime())
    {
    }
}
