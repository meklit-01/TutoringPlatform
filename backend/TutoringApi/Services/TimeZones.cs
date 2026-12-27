namespace TutoringApi.Services;

public static class TimeZones
{
    /// <summary>Accepts IANA ids only, because that is what browsers understand.</summary>
    public static bool IsValid(string? id) =>
        !string.IsNullOrWhiteSpace(id)
        && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var tz)
        && (tz.HasIanaId || id == "UTC");

    /// <summary>
    /// Converts a wall-clock time in a zone to UTC.
    /// Returns null if the time does not exist (clocks jumped forward).
    /// If it happens twice (clocks went back), the first occurrence is used.
    /// </summary>
    public static DateTime? LocalToUtc(DateTime local, TimeZoneInfo tz)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (tz.IsInvalidTime(local)) return null;

        // The first occurrence is the one with the larger offset.
        var offset = tz.IsAmbiguousTime(local)
            ? tz.GetAmbiguousTimeOffsets(local).Max()
            : tz.GetUtcOffset(local);

        return DateTime.SpecifyKind(local - offset, DateTimeKind.Utc);
    }
}
