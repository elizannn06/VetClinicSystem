namespace VetClinicSystem.DTOs;

public record VaccinationScheduleDto(
    int PetId,
    string PetName,
    List<VaccinationDto> History,
    List<UpcomingVaccinationDto> Upcoming);