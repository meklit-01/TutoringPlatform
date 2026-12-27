using System.Text.Json.Serialization;

namespace TutoringApi.Models;

[JsonConverter(typeof(JsonStringEnumConverter<SessionStatus>))]
public enum SessionStatus { Scheduled, Completed, Cancelled }
