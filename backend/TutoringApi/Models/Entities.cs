using System.Text.Json.Serialization;

namespace TutoringApi.Models;

public record Subject(int Id, string Name);

// TimeZoneId is an IANA name, e.g. "Europe/London".
public record Tutor(int Id, string Name, string Email, string TimeZoneId, List<int> SubjectIds)
{
    public List<AvailabilityWindow> Availability { get; init; } = [];
}

public record Student(int Id, string Name, string Email, string TimeZoneId);

/// <summary>
/// A weekly rule in the TUTOR'S LOCAL time ("Mondays 09:00-12:00").
/// It is deliberately not stored in UTC: the UTC value changes with daylight saving.
/// </summary>
public record AvailabilityWindow(int Id, DayOfWeek Day, TimeOnly Start, TimeOnly End);

[JsonConverter(typeof(JsonStringEnumConverter<SessionStatus>))]
public enum SessionStatus { Scheduled, Completed, Cancelled }

public record Rating(int Stars, string? Comment);

/// <summary>A booked session is a fixed instant, so it is stored in UTC.</summary>
public class Session
{
    public int Id { get; init; }
    public int TutorId { get; init; }
    public int StudentId { get; init; }
    public int SubjectId { get; init; }
    public DateTime StartUtc { get; init; }
    public DateTime EndUtc { get; init; }
    public SessionStatus Status { get; set; }
    public Rating? Rating { get; set; }

    public bool Overlaps(DateTime start, DateTime end) =>
        Status != SessionStatus.Cancelled && StartUtc < end && start < EndUtc;
}
