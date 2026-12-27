using TutoringApi.Models;

namespace TutoringApi.Services;

public record Slot(DateTime StartUtc, DateTime EndUtc);

public static class SlotGenerator
{
    /// <summary>
    /// Turns weekly local-time rules into real UTC slots that start in [fromUtc, toUtc).
    /// </summary>
    public static IEnumerable<Slot> Generate(
        IEnumerable<AvailabilityWindow> windows, TimeZoneInfo tutorZone,
        DateTime fromUtc, DateTime toUtc, int durationMinutes)
    {
        var rules = windows.ToList();
        var length = TimeSpan.FromMinutes(durationMinutes);

        // The tutor's calendar date can differ from the UTC date, so pad by one day.
        var first = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(fromUtc, tutorZone)).AddDays(-1);
        var last = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(toUtc, tutorZone)).AddDays(1);
        var slots = new List<Slot>();

        for (var date = first; date <= last; date = date.AddDays(1))
        foreach (var rule in rules.Where(r => r.Day == date.DayOfWeek))
        {
            var windowEnd = date.ToDateTime(rule.End);
            for (var local = date.ToDateTime(rule.Start); local + length <= windowEnd; local += length)
            {
                if (TimeZones.LocalToUtc(local, tutorZone) is not { } start) continue;
                if (start >= fromUtc && start < toUtc)
                    slots.Add(new Slot(start, start + length));
            }
        }

        return slots.OrderBy(s => s.StartUtc);
    }
}
