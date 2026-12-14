namespace VetClinicSystem.DTOs;

public record AvailableVeterinarianDto(int VeterinarianId, string VeterinarianName, List<DateTime> StartTimes);