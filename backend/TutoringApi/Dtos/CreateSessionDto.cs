namespace TutoringApi.Dtos;

public record CreateSessionDto(int TutorId, int StudentId, int SubjectId, string? StartUtc, int DurationMinutes);
