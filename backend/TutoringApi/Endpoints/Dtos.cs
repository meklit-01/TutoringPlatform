namespace TutoringApi.Endpoints;

public record SubjectInput(string? Name);
public record TutorInput(string? Name, string? Email, string? TimeZoneId, int[]? SubjectIds);
public record StudentInput(string? Name, string? Email, string? TimeZoneId);
public record AvailabilityInput(DayOfWeek Day, TimeOnly Start, TimeOnly End);
public record BookingInput(int TutorId, int StudentId, int SubjectId, string? StartUtc, int DurationMinutes);
public record RatingInput(int Stars, string? Comment);
