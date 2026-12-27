namespace TutoringApi.Services;

public static class PersonValidator
{
    /// <summary>Returns an error message, or null when the input is valid.</summary>
    public static string? Check(string? name, string? email, string? zone) =>
        string.IsNullOrWhiteSpace(name) ? "Name is required."
        : string.IsNullOrWhiteSpace(email) || !email.Contains('@') ? "A valid email is required."
        : !TimeZones.IsValid(zone) ? "Unknown time zone. Use an IANA name such as Europe/London."
        : null;
}
