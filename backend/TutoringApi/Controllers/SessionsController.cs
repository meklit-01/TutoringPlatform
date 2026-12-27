using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using TutoringApi.Data;
using TutoringApi.Dtos;
using TutoringApi.Models;
using TutoringApi.Services;

namespace TutoringApi.Controllers;

public partial class SessionsController(Store store, TimeProvider clock) : ApiControllerBase
{
    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$", RegexOptions.IgnoreCase)]
    private static partial Regex HasOffset();

    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    [HttpGet]
    public IActionResult GetAll(int? studentId, int? tutorId) => Ok(store.Read(db => db.Sessions
        .Where(s => (studentId is null || s.StudentId == studentId)
                 && (tutorId is null || s.TutorId == tutorId))
        .OrderByDescending(s => s.StartUtc)
        .Select(s =>
        {
            var tutor = db.Tutors.First(t => t.Id == s.TutorId);
            return new SessionDto(
                s.Id, s.StartUtc, s.EndUtc, s.Status.ToString(),
                s.TutorId, tutor.Name, tutor.TimeZoneId,
                s.StudentId, db.Students.First(x => x.Id == s.StudentId).Name,
                db.Subjects.First(x => x.Id == s.SubjectId).Name,
                s.Rating?.Stars, s.Rating?.Comment);
        })
        .ToList()));

    [HttpPost]
    public IActionResult Book(CreateSessionDto input)
    {
        // Refuse "2027-01-05T10:00:00": without Z or an offset the instant is unknown.
        if (input.StartUtc is null || !HasOffset().IsMatch(input.StartUtc)
            || !DateTimeOffset.TryParse(input.StartUtc, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            return Fail("startUtc must be an ISO time ending in Z or an offset.");
        if (!BookingRules.Durations.Contains(input.DurationMinutes)) return Fail("Duration must be 30, 60 or 90.");

        var start = parsed.UtcDateTime;
        var now = UtcNow;
        if (start <= now) return Fail("That time is in the past.");
        if (start > now.AddDays(7 * 13)) return Fail("Bookings open 13 weeks ahead.");
        var end = start.AddMinutes(input.DurationMinutes);

        // The check and the insert happen under the same lock.
        return store.Write<IActionResult>(db =>
        {
            var tutor = db.Tutors.FirstOrDefault(t => t.Id == input.TutorId);
            if (tutor is null) return Fail("Tutor not found.");
            if (db.Students.All(s => s.Id != input.StudentId)) return Fail("Student not found.");
            if (!tutor.SubjectIds.Contains(input.SubjectId)) return Fail("This tutor does not teach that subject.");

            var zone = TimeZoneInfo.FindSystemTimeZoneById(tutor.TimeZoneId);
            var offered = SlotGenerator
                .Generate(tutor.Availability, zone, start, start.AddSeconds(1), input.DurationMinutes)
                .Any(s => s.StartUtc == start);
            if (!offered) return Fail("The tutor is not available at that time.");

            if (db.Sessions.Any(s => (s.TutorId == input.TutorId || s.StudentId == input.StudentId) && s.Overlaps(start, end)))
                return Clash("The tutor or student already has a session then.");

            var session = new Session
            {
                Id = db.NextId(), TutorId = input.TutorId, StudentId = input.StudentId,
                SubjectId = input.SubjectId, StartUtc = start, EndUtc = end, Status = SessionStatus.Scheduled
            };
            db.Sessions.Add(session);
            return Created($"/api/sessions/{session.Id}", session);
        });
    }

    [HttpPost("{id:int}/cancel")]
    public IActionResult Cancel(int id) => store.Write<IActionResult>(db =>
    {
        var session = db.Sessions.FirstOrDefault(s => s.Id == id);
        if (session is null) return NotFound();
        if (session.Status != SessionStatus.Scheduled || session.StartUtc <= UtcNow)
            return Clash("Only upcoming sessions can be cancelled.");
        session.Status = SessionStatus.Cancelled;
        return NoContent();
    });

    [HttpPost("{id:int}/complete")]
    public IActionResult Complete(int id) => store.Write<IActionResult>(db =>
    {
        var session = db.Sessions.FirstOrDefault(s => s.Id == id);
        if (session is null) return NotFound();
        if (session.Status != SessionStatus.Scheduled || session.EndUtc > UtcNow)
            return Clash("Only a scheduled session that has ended can be completed.");
        session.Status = SessionStatus.Completed;
        return NoContent();
    });

    [HttpPost("{id:int}/rating")]
    public IActionResult Rate(int id, CreateRatingDto input)
    {
        if (input.Stars is < 1 or > 5) return Fail("Stars must be 1 to 5.");

        return store.Write<IActionResult>(db =>
        {
            var session = db.Sessions.FirstOrDefault(s => s.Id == id);
            if (session is null) return NotFound();
            if (session.Status != SessionStatus.Completed) return Clash("Only completed sessions can be rated.");
            if (session.Rating is not null) return Clash("Already rated.");
            session.Rating = new Rating(input.Stars, input.Comment?.Trim());
            return NoContent();
        });
    }
}
