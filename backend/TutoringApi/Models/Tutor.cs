namespace TutoringApi.Models;

// TimeZoneId is an IANA name, e.g. "Europe/London".
public record Tutor(int Id, string Name, string Email, string TimeZoneId, List<int> SubjectIds)
{
    public List<AvailabilityWindow> Availability { get; init; } = [];
}
