namespace VetClinicSystem.DTOs;

public record VeterinarianDto(
    int Id,
    string FullName,
    string Email,
    string? Specialties,
    bool IsActive,
    List<int> ServiceIds,
    List<string> ServiceNames);