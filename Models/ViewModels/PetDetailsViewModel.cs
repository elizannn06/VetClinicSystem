using VetClinicSystem.DTOs;

namespace VetClinicSystem.Models.ViewModels;

public class PetDetailsViewModel
{
    public PetDto Pet { get; set; } = null!;
    public List<VaccinationDto> Vaccinations { get; set; } = new();
}