using TutoringApi.Data;
using TutoringApi.Models;
using TutoringApi.Services;

namespace TutoringApi.Endpoints;

public static class PeopleEndpoints
{
    public static void MapPeople(this RouteGroupBuilder api)
    {
        api.MapGet("/subjects", (Store store) =>
            store.Read(db => db.Subjects.OrderBy(s => s.Name).ToList()));

        api.MapPost("/subjects", (SubjectInput input, Store store) =>
        {
            var name = input.Name?.Trim();
            if (string.IsNullOrEmpty(name)) return Fail("Subject name is required.");

            return store.Write(db =>
            {
                if (db.Subjects.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                    return Conflict("That subject already exists.");
                var subject = new Subject(db.NextId(), name);
                db.Subjects.Add(subject);
                return Results.Created($"/api/subjects/{subject.Id}", subject);
            });
        });

        api.MapGet("/tutors", (int? subjectId, Store store) => store.Read(db => db.Tutors
            .Where(t => subjectId is null || t.SubjectIds.Contains(subjectId.Value))
            .OrderBy(t => t.Name)
            .Select(t =>
            {
                var stars = db.Sessions.Where(s => s.TutorId == t.Id && s.Rating != null)
                    .Select(s => s.Rating!.Stars).ToList();
                return new
                {
                    t.Id, t.Name, t.Email, t.TimeZoneId,
                    Subjects = db.Subjects.Where(s => t.SubjectIds.Contains(s.Id)).ToList(),
                    Availability = t.Availability.OrderBy(a => a.Day).ThenBy(a => a.Start).ToList(),
                    RatingCount = stars.Count,
                    AverageRating = stars.Count == 0 ? (double?)null : Math.Round(stars.Average(), 1)
                };
            })
            .ToList()));

        api.MapPost("/tutors", (TutorInput input, Store store) =>
        {
            if (CheckPerson(input.Name, input.Email, input.TimeZoneId) is { } error) return Fail(error);
            var email = input.Email!.Trim().ToLowerInvariant();
            var ids = (input.SubjectIds ?? []).Distinct().ToList();

            return store.Write(db =>
            {
                if (db.Tutors.Any(t => t.Email == email)) return Conflict("Email already used.");
                if (ids.Count == 0 || ids.Any(id => db.Subjects.All(s => s.Id != id)))
                    return Fail("Choose at least one valid subject.");

                var tutor = new Tutor(db.NextId(), input.Name!.Trim(), email, input.TimeZoneId!, ids);
                db.Tutors.Add(tutor);
                return Results.Created($"/api/tutors/{tutor.Id}", tutor);
            });
        });

        api.MapPost("/tutors/{id:int}/availability", (int id, AvailabilityInput input, Store store) =>
        {
            if (!Enum.IsDefined(input.Day)) return Fail("Day must be 0 (Sunday) to 6 (Saturday).");
            if (input.End <= input.Start) return Fail("End must be after start (windows cannot cross midnight).");

            return store.Write(db =>
            {
                var tutor = db.Tutors.FirstOrDefault(t => t.Id == id);
                if (tutor is null) return Results.NotFound();
                if (tutor.Availability.Any(a => a.Day == input.Day && input.Start < a.End && a.Start < input.End))
                    return Conflict("This overlaps an existing window.");

                var window = new AvailabilityWindow(db.NextId(), input.Day, input.Start, input.End);
                tutor.Availability.Add(window);
                return Results.Created($"/api/tutors/{id}/availability/{window.Id}", window);
            });
        });

        // Removing a window does not cancel sessions that are already booked.
        api.MapDelete("/tutors/{id:int}/availability/{windowId:int}", (int id, int windowId, Store store) =>
            store.Write(db =>
                db.Tutors.FirstOrDefault(t => t.Id == id)?.Availability.RemoveAll(a => a.Id == windowId) > 0
                    ? Results.NoContent() : Results.NotFound()));

        api.MapGet("/students", (Store store) =>
            store.Read(db => db.Students.OrderBy(s => s.Name).ToList()));

        api.MapPost("/students", (StudentInput input, Store store) =>
        {
            if (CheckPerson(input.Name, input.Email, input.TimeZoneId) is { } error) return Fail(error);
            var email = input.Email!.Trim().ToLowerInvariant();

            return store.Write(db =>
            {
                if (db.Students.Any(s => s.Email == email)) return Conflict("Email already used.");
                var student = new Student(db.NextId(), input.Name!.Trim(), email, input.TimeZoneId!);
                db.Students.Add(student);
                return Results.Created($"/api/students/{student.Id}", student);
            });
        });
    }

    private static string? CheckPerson(string? name, string? email, string? zone) =>
        string.IsNullOrWhiteSpace(name) ? "Name is required."
        : string.IsNullOrWhiteSpace(email) || !email.Contains('@') ? "A valid email is required."
        : !TimeZones.IsValid(zone) ? "Unknown time zone. Use an IANA name such as Europe/London."
        : null;

    internal static IResult Fail(string message) => Results.BadRequest(new { error = message });
    internal static IResult Conflict(string message) => Results.Conflict(new { error = message });
}
