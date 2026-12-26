namespace SongClue.Web.Services;

/// <summary>
/// Converts between stored UTC instants and the venue's configured wall-clock timezone so
/// cloud hosting (typically UTC) never shifts Florida game dates or times.
/// </summary>
public sealed class VenueTime
{
    private const string DefaultIanaZone = "America/New_York";
    private const string FallbackWindowsZone = "Eastern Standard Time";

    public VenueTime(IConfiguration configuration)
    {
        var configured = configuration["SongClue:TimeZone"];
        Zone = ResolveZone(string.IsNullOrWhiteSpace(configured) ? DefaultIanaZone : configured.Trim());
    }

    public TimeZoneInfo Zone { get; }

    public DateTimeOffset ToVenueTime(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Zone);

    public DateTimeOffset FromVenueLocal(DateTime localWallTime)
    {
        var unspecified = DateTime.SpecifyKind(localWallTime, DateTimeKind.Unspecified);
        var offset = Zone.GetUtcOffset(unspecified);

        return new DateTimeOffset(unspecified, offset).ToUniversalTime();
    }

    public DateOnly Today() =>
        DateOnly.FromDateTime(ToVenueTime(DateTimeOffset.UtcNow).DateTime);

    public DateTime NextTuesdayAt(int hour = 19)
    {
        var date = Today().ToDateTime(TimeOnly.MinValue).AddDays(1);

        while (date.DayOfWeek != DayOfWeek.Tuesday)
        {
            date = date.AddDays(1);
        }

        return DateTime.SpecifyKind(date.AddHours(hour), DateTimeKind.Unspecified);
    }

    private static TimeZoneInfo ResolveZone(string id)
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var configured))
        {
            return configured;
        }

        if (TimeZoneInfo.TryFindSystemTimeZoneById(FallbackWindowsZone, out var fallback))
        {
            return fallback;
        }

        return TimeZoneInfo.Local;
    }
}
