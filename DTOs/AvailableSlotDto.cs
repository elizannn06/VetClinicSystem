namespace VetClinicSystem.DTOs;

public record AvailableSlotDto(int VeterinarianId, string VeterinarianName, DateTime Start, DateTime End);