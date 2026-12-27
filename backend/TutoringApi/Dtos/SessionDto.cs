namespace TutoringApi.Dtos;

public record SessionDto(
    int Id, DateTime StartUtc, DateTime EndUtc, string Status,
    int TutorId, string TutorName, string TutorTimeZoneId,
    int StudentId, string StudentName, string SubjectName,
    int? Stars, string? Comment);
