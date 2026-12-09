namespace VetClinicSystem.DTOs;

public record VaccinationDto(int Id, int PetId, string VaccineName, DateOnly VaccinationDate, DateOnly? NextDoseDate);