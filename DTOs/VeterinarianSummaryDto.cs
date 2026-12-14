namespace VetClinicSystem.DTOs;

public record VeterinarianSummaryDto(int Id, string FullName, string? Specialties, List<string> ServiceNames);