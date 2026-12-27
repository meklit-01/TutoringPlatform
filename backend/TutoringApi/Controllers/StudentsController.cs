using Microsoft.AspNetCore.Mvc;
using TutoringApi.Data;
using TutoringApi.Dtos;
using TutoringApi.Models;
using TutoringApi.Services;

namespace TutoringApi.Controllers;

public class StudentsController(Store store) : ApiControllerBase
{
    [HttpGet]
    public IActionResult GetAll() =>
        Ok(store.Read(db => db.Students.OrderBy(s => s.Name).ToList()));

    [HttpPost]
    public IActionResult Create(CreateStudentDto input)
    {
        if (PersonValidator.Check(input.Name, input.Email, input.TimeZoneId) is { } error) return Fail(error);
        var email = input.Email!.Trim().ToLowerInvariant();

        return store.Write<IActionResult>(db =>
        {
            if (db.Students.Any(s => s.Email == email)) return Clash("Email already used.");
            var student = new Student(db.NextId(), input.Name!.Trim(), email, input.TimeZoneId!);
            db.Students.Add(student);
            return Created($"/api/students/{student.Id}", student);
        });
    }
}
