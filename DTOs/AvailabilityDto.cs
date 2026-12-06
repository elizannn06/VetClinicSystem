namespace VetClinicSystem.DTOs;

public record AvailabilityDto(int Id, int VeterinarianId, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);