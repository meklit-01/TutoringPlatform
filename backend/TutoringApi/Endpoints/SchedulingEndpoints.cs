using System.Globalization;
using System.Text.RegularExpressions;
using TutoringApi.Data;
using TutoringApi.Models;
using TutoringApi.Services;
using static TutoringApi.Endpoints.PeopleEndpoints;

namespace TutoringApi.Endpoints;

public static partial class SchedulingEndpoints
{
    private static readonly int[] Durations = [30, 60, 90];

    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$", RegexOptions.IgnoreCase)]
    private static partial Regex HasOffset();

    public static void MapScheduling(this RouteGroupBuilder api)
    {
        api.MapGet("/tutors/{id:int}/slots", (
            int id, int? week, int? duration, int? studentId, Store store, TimeProvider clock) =>
        {
            var minutes = duration ?? 60;
            if (!Durations.Contains(minutes)) return Fail("Duration must be 30, 60 or 90.");
            var page = week ?? 0;
            if (page is < 0 or > 12) return Fail("Week must be between 0 and 12.");

            var now = clock.GetUtcNow().UtcDateTime;
            var from = now.AddDays(7 * page);
            var to = from.AddDays(7);

            return store.Read(db =>
            {
                var tutor = db.Tutors.FirstOrDefault(t => t.Id == id);
                if (tutor is null) return Results.NotFound();

                var busy = db.Sessions.Where(s => s.TutorId == id || s.StudentId == studentId).ToList();
                var zone = TimeZoneInfo.FindSystemTimeZoneById(tutor.TimeZoneId);
                var free = SlotGenerator.Generate(tutor.Availability, zone, from, to, minutes)
                    .Where(slot => slot.StartUtc > now)
                    .Where(slot => !busy.Any(b => b.Overlaps(slot.StartUtc, slot.EndUtc)))
                    .ToList();
                return Results.Ok(free);
            });
        });

        api.MapGet("/sessions", (int? studentId, int? tutorId, Store store) => store.Read(db => db.Sessions
            .Where(s => (studentId is null || s.StudentId == studentId)
                     && (tutorId is null || s.TutorId == tutorId))
            .OrderByDescending(s => s.StartUtc)
            .Select(s =>
            {
                var tutor = db.Tutors.First(t => t.Id == s.TutorId);
                return new
                {
                    s.Id, s.StartUtc, s.EndUtc, Status = s.Status.ToString(),
                    s.TutorId, TutorName = tutor.Name, TutorTimeZoneId = tutor.TimeZoneId,
                    s.StudentId, StudentName = db.Students.First(x => x.Id == s.StudentId).Name,
                    SubjectName = db.Subjects.First(x => x.Id == s.SubjectId).Name,
                    s.Rating?.Stars, s.Rating?.Comment
                };
            })
            .ToList()));

        api.MapPost("/sessions", (BookingInput input, Store store, TimeProvider clock) =>
        {
            // Refuse "2027-01-05T10:00:00": without Z or an offset the instant is unknown.
            if (input.StartUtc is null || !HasOffset().IsMatch(input.StartUtc)
                || !DateTimeOffset.TryParse(input.StartUtc, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                return Fail("startUtc must be an ISO time ending in Z or an offset.");
            if (!Durations.Contains(input.DurationMinutes)) return Fail("Duration must be 30, 60 or 90.");

            var start = parsed.UtcDateTime;
            var now = clock.GetUtcNow().UtcDateTime;
            if (start <= now) return Fail("That time is in the past.");
            if (start > now.AddDays(7 * 13)) return Fail("Bookings open 13 weeks ahead.");
            var end = start.AddMinutes(input.DurationMinutes);

            // The check and the insert happen under the same lock.
            return store.Write(db =>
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
                    return Conflict("The tutor or student already has a session then.");

                var session = new Session
                {
                    Id = db.NextId(), TutorId = input.TutorId, StudentId = input.StudentId,
                    SubjectId = input.SubjectId, StartUtc = start, EndUtc = end, Status = SessionStatus.Scheduled
                };
                db.Sessions.Add(session);
                return Results.Created($"/api/sessions/{session.Id}", session);
            });
        });

        api.MapPost("/sessions/{id:int}/cancel", (int id, Store store, TimeProvider clock) => store.Write(db =>
        {
            var session = db.Sessions.FirstOrDefault(s => s.Id == id);
            if (session is null) return Results.NotFound();
            if (session.Status != SessionStatus.Scheduled || session.StartUtc <= clock.GetUtcNow().UtcDateTime)
                return Conflict("Only upcoming sessions can be cancelled.");
            session.Status = SessionStatus.Cancelled;
            return Results.NoContent();
        }));

        api.MapPost("/sessions/{id:int}/complete", (int id, Store store, TimeProvider clock) => store.Write(db =>
        {
            var session = db.Sessions.FirstOrDefault(s => s.Id == id);
            if (session is null) return Results.NotFound();
            if (session.Status != SessionStatus.Scheduled || session.EndUtc > clock.GetUtcNow().UtcDateTime)
                return Conflict("Only a scheduled session that has ended can be completed.");
            session.Status = SessionStatus.Completed;
            return Results.NoContent();
        }));

        api.MapPost("/sessions/{id:int}/rating", (int id, RatingInput input, Store store) =>
        {
            if (input.Stars is < 1 or > 5) return Fail("Stars must be 1 to 5.");

            return store.Write(db =>
            {
                var session = db.Sessions.FirstOrDefault(s => s.Id == id);
                if (session is null) return Results.NotFound();
                if (session.Status != SessionStatus.Completed) return Conflict("Only completed sessions can be rated.");
                if (session.Rating is not null) return Conflict("Already rated.");
                session.Rating = new Rating(input.Stars, input.Comment?.Trim());
                return Results.NoContent();
            });
        });
    }
}
