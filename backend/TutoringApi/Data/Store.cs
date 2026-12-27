using System.Text.Json;
using TutoringApi.Models;

namespace TutoringApi.Data;

public class Database
{
    public int LastId { get; set; }
    public List<Subject> Subjects { get; set; } = [];
    public List<Tutor> Tutors { get; set; } = [];
    public List<Student> Students { get; set; } = [];
    public List<Session> Sessions { get; set; } = [];

    public int NextId() => ++LastId;
}

/// <summary>
/// A very small database: objects in memory, saved to a JSON file.
/// Every access goes through one lock, so "check then add" (booking) cannot race.
/// Good for one server process. Swap for EF Core when you need more.
/// </summary>
public class Store
{
    private readonly Lock _lock = new();
    private readonly string _path;
    private readonly Database _db;

    public Store(string path, DateTime nowUtc)
    {
        _path = path;
        if (File.Exists(path))
        {
            _db = JsonSerializer.Deserialize<Database>(File.ReadAllText(path))!;
        }
        else
        {
            _db = Seed.Create(nowUtc);
            Save();
        }
    }

    public T Read<T>(Func<Database, T> query)
    {
        lock (_lock) return query(_db);
    }

    /// <summary>Runs a change and saves. The change must validate before it modifies anything.</summary>
    public T Write<T>(Func<Database, T> change)
    {
        lock (_lock)
        {
            var result = change(_db);
            Save();
            return result;
        }
    }

    private void Save()
    {
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(_db, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, _path, overwrite: true);
    }
}
