namespace TutoringApi.Models;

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
