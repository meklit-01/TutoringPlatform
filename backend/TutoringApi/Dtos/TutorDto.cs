using TutoringApi.Models;

namespace TutoringApi.Dtos;

public record TutorDto(
    int Id, string Name, string Email, string TimeZoneId,
    List<Subject> Subjects, List<AvailabilityWindow> Availability,
    int RatingCount, double? AverageRating);
