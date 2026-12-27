namespace TutoringApi.Models;

/// <summary>
/// A weekly rule in the TUTOR'S LOCAL time ("Mondays 09:00-12:00").
/// It is deliberately not stored in UTC: the UTC value changes with daylight saving.
/// </summary>
public record AvailabilityWindow(int Id, DayOfWeek Day, TimeOnly Start, TimeOnly End);
