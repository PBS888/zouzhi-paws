namespace ZouzhiPaws;

internal static class LocalDay
{
    // DateOnly serializes as yyyy-MM-dd. Always use the wall date of the supplied local instant.
    internal static DateOnly GetLocalDateKey(DateTimeOffset local) => DateOnly.FromDateTime(local.DateTime);

    internal static TimeSpan UntilMidnight(DateTimeOffset local, TimeZoneInfo zone)
    {
        var next = local.Date.AddDays(1);
        // Some time zones skip midnight or repeat it. Use the first valid occurrence.
        while (zone.IsInvalidTime(next)) next = next.AddMinutes(1);
        var offset = zone.IsAmbiguousTime(next) ? zone.GetAmbiguousTimeOffsets(next).Max() : zone.GetUtcOffset(next);
        var delay = new DateTimeOffset(next, offset) - local;
        return delay < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : delay;
    }
}
