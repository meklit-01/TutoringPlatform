using Microsoft.AspNetCore.Mvc;
using TutoringApi.Data;
using TutoringApi.Dtos;
using TutoringApi.Models;

namespace TutoringApi.Controllers;

public class SubjectsController(Store store) : ApiControllerBase
{
    [HttpGet]
    public IActionResult GetAll() =>
        Ok(store.Read(db => db.Subjects.OrderBy(s => s.Name).ToList()));

    [HttpPost]
    public IActionResult Create(CreateSubjectDto input)
    {
        var name = input.Name?.Trim();
        if (string.IsNullOrEmpty(name)) return Fail("Subject name is required.");

        return store.Write<IActionResult>(db =>
        {
            if (db.Subjects.Any(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                return Clash("That subject already exists.");
            var subject = new Subject(db.NextId(), name);
            db.Subjects.Add(subject);
            return Created($"/api/subjects/{subject.Id}", subject);
        });
    }
}
