namespace TutoringApi.Dtos;

public record CreateAvailabilityDto(DayOfWeek Day, TimeOnly Start, TimeOnly End);
