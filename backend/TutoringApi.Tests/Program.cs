// Timezone tests with no test framework: dotnet run --project TutoringApi.Tests
using TutoringApi.Models;
using TutoringApi.Services;

var failed = 0;
void Check(string name, bool ok)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    if (!ok) failed++;
}

static DateTime Utc(int y, int m, int d, int h = 0, int min = 0) => new(y, m, d, h, min, 0, DateTimeKind.Utc);
static TimeZoneInfo Zone(string id) => TimeZoneInfo.FindSystemTimeZoneById(id);
static List<DateTime> Starts(DayOfWeek day, int from, int to, string zone, DateTime a, DateTime b) =>
    SlotGenerator.Generate([new AvailabilityWindow(1, day, new TimeOnly(from, 0), new TimeOnly(to, 0))], Zone(zone), a, b, 60)
        .Select(s => s.StartUtc).ToList();

// London moves its clocks on 28 March 2027.
Check("09:00 in London changes UTC time across daylight saving",
    Starts(DayOfWeek.Monday, 9, 10, "Europe/London", Utc(2027, 3, 22), Utc(2027, 4, 1))
        .SequenceEqual([Utc(2027, 3, 22, 9), Utc(2027, 3, 29, 8)]));

// New York jumps from 02:00 to 03:00 on 14 March 2027.
Check("a skipped hour is not offered",
    Starts(DayOfWeek.Sunday, 1, 4, "America/New_York", Utc(2027, 3, 14), Utc(2027, 3, 15))
        .SequenceEqual([Utc(2027, 3, 14, 6), Utc(2027, 3, 14, 7)]));

// New York repeats 01:00-02:00 on 7 November 2027.
Check("a repeated hour uses the first occurrence",
    TimeZones.LocalToUtc(new DateTime(2027, 11, 7, 1, 30, 0), Zone("America/New_York")) == Utc(2027, 11, 7, 5, 30));

Check("Monday in Tokyo can be Sunday in UTC",
    Starts(DayOfWeek.Monday, 8, 9, "Asia/Tokyo", Utc(2027, 1, 3), Utc(2027, 1, 4))
        .SequenceEqual([Utc(2027, 1, 3, 23)]));

Check("valid zone is accepted", TimeZones.IsValid("Europe/Istanbul"));
Check("unknown zone is rejected", !TimeZones.IsValid("Mars/Olympus"));

return failed == 0 ? 0 : 1;
