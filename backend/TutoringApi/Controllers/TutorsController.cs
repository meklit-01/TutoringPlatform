using Microsoft.AspNetCore.Mvc;
using TutoringApi.Data;
using TutoringApi.Dtos;
using TutoringApi.Models;
using TutoringApi.Services;

namespace TutoringApi.Controllers;

public class TutorsController(Store store, TimeProvider clock) : ApiControllerBase
{
    [HttpGet]
    public IActionResult GetAll(int? subjectId) => Ok(store.Read(db => db.Tutors
        .Where(t => subjectId is null || t.SubjectIds.Contains(subjectId.Value))
        .OrderBy(t => t.Name)
        .Select(t =>
        {
            var stars = db.Sessions.Where(s => s.TutorId == t.Id && s.Rating != null)
                .Select(s => s.Rating!.Stars).ToList();
            return new TutorDto(
                t.Id, t.Name, t.Email, t.TimeZoneId,
                db.Subjects.Where(s => t.SubjectIds.Contains(s.Id)).ToList(),
                t.Availability.OrderBy(a => a.Day).ThenBy(a => a.Start).ToList(),
                stars.Count,
                stars.Count == 0 ? null : Math.Round(stars.Average(), 1));
        })
        .ToList()));

    [HttpPost]
    public IActionResult Create(CreateTutorDto input)
    {
        if (PersonValidator.Check(input.Name, input.Email, input.TimeZoneId) is { } error) return Fail(error);
        var email = input.Email!.Trim().ToLowerInvariant();
        var ids = (input.SubjectIds ?? []).Distinct().ToList();

        return store.Write<IActionResult>(db =>
        {
            if (db.Tutors.Any(t => t.Email == email)) return Clash("Email already used.");
            if (ids.Count == 0 || ids.Any(id => db.Subjects.All(s => s.Id != id)))
                return Fail("Choose at least one valid subject.");

            var tutor = new Tutor(db.NextId(), input.Name!.Trim(), email, input.TimeZoneId!, ids);
            db.Tutors.Add(tutor);
            return Created($"/api/tutors/{tutor.Id}", tutor);
        });
    }

    [HttpPost("{id:int}/availability")]
    public IActionResult AddAvailability(int id, CreateAvailabilityDto input)
    {
        if (!Enum.IsDefined(input.Day)) return Fail("Day must be 0 (Sunday) to 6 (Saturday).");
        if (input.End <= input.Start) return Fail("End must be after start (windows cannot cross midnight).");

        return store.Write<IActionResult>(db =>
        {
            var tutor = db.Tutors.FirstOrDefault(t => t.Id == id);
            if (tutor is null) return NotFound();
            if (tutor.Availability.Any(a => a.Day == input.Day && input.Start < a.End && a.Start < input.End))
                return Clash("This overlaps an existing window.");

            var window = new AvailabilityWindow(db.NextId(), input.Day, input.Start, input.End);
            tutor.Availability.Add(window);
            return Created($"/api/tutors/{id}/availability/{window.Id}", window);
        });
    }

    // Removing a window does not cancel sessions that are already booked.
    [HttpDelete("{id:int}/availability/{windowId:int}")]
    public IActionResult RemoveAvailability(int id, int windowId) =>
        store.Write<IActionResult>(db =>
            db.Tutors.FirstOrDefault(t => t.Id == id)?.Availability.RemoveAll(a => a.Id == windowId) > 0
                ? NoContent() : NotFound());

    [HttpGet("{id:int}/slots")]
    public IActionResult GetSlots(int id, int? week, int? duration, int? studentId)
    {
        var minutes = duration ?? 60;
        if (!BookingRules.Durations.Contains(minutes)) return Fail("Duration must be 30, 60 or 90.");
        var page = week ?? 0;
        if (page is < 0 or > 12) return Fail("Week must be between 0 and 12.");

        var now = clock.GetUtcNow().UtcDateTime;
        var from = now.AddDays(7 * page);
        var to = from.AddDays(7);

        return store.Read<IActionResult>(db =>
        {
            var tutor = db.Tutors.FirstOrDefault(t => t.Id == id);
            if (tutor is null) return NotFound();

            var busy = db.Sessions.Where(s => s.TutorId == id || s.StudentId == studentId).ToList();
            var zone = TimeZoneInfo.FindSystemTimeZoneById(tutor.TimeZoneId);
            var free = SlotGenerator.Generate(tutor.Availability, zone, from, to, minutes)
                .Where(slot => slot.StartUtc > now)
                .Where(slot => !busy.Any(b => b.Overlaps(slot.StartUtc, slot.EndUtc)))
                .ToList();
            return Ok(free);
        });
    }
}
