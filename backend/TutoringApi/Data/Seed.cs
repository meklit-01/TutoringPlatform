using TutoringApi.Models;

namespace TutoringApi.Data;

public static class Seed
{
    public static Database Create(DateTime nowUtc)
    {
        var db = new Database();

        Subject Sub(string name) { var s = new Subject(db.NextId(), name); db.Subjects.Add(s); return s; }
        var math = Sub("Mathematics");
        var english = Sub("English");
        var physics = Sub("Physics");
        var coding = Sub("Programming");

        Tutor AddTutor(string name, string email, string zone, int from, int to, params Subject[] subjects)
        {
            var tutor = new Tutor(db.NextId(), name, email, zone, subjects.Select(s => s.Id).ToList())
            {
                // Monday to Friday, in the tutor's own time.
                Availability = Enumerable.Range(1, 5)
                    .Select(d => new AvailabilityWindow(db.NextId(), (DayOfWeek)d, new TimeOnly(from, 0), new TimeOnly(to, 0)))
                    .ToList()
            };
            db.Tutors.Add(tutor);
            return tutor;
        }
        var abebe = AddTutor("Abebe Kebede", "abebe@example.com", "Africa/Addis_Ababa", 9, 17, math, physics);
        var emma = AddTutor("Emma Clarke", "emma@example.com", "Europe/London", 13, 20, english);
        AddTutor("Luis Ortega", "luis@example.com", "America/New_York", 8, 14, coding, math);

        var sara = new Student(db.NextId(), "Sara Tesfaye", "sara@example.com", "Europe/Istanbul");
        var kenji = new Student(db.NextId(), "Kenji Mori", "kenji@example.com", "Asia/Tokyo");
        db.Students.AddRange([sara, kenji]);

        // Two past sessions, so you can try "Complete" and ratings straight away.
        var day = nowUtc.Date;
        db.Sessions.Add(new Session
        {
            Id = db.NextId(), TutorId = abebe.Id, StudentId = kenji.Id, SubjectId = math.Id,
            StartUtc = day.AddDays(-2).AddHours(7), EndUtc = day.AddDays(-2).AddHours(8),
            Status = SessionStatus.Scheduled
        });
        db.Sessions.Add(new Session
        {
            Id = db.NextId(), TutorId = emma.Id, StudentId = sara.Id, SubjectId = english.Id,
            StartUtc = day.AddDays(-3).AddHours(14), EndUtc = day.AddDays(-3).AddHours(15),
            Status = SessionStatus.Completed, Rating = new Rating(5, "Very clear lesson.")
        });

        return db;
    }
}
