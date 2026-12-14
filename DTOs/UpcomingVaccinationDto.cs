namespace VetClinicSystem.DTOs;

public record UpcomingVaccinationDto(int VaccinationId, string VaccineName, DateOnly NextDoseDate, int DaysLeft);