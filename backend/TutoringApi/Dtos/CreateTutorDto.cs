namespace TutoringApi.Dtos;

public record CreateTutorDto(string? Name, string? Email, string? TimeZoneId, int[]? SubjectIds);
