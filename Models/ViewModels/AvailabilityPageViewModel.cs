using VetClinicSystem.DTOs;

namespace VetClinicSystem.Models.ViewModels;

public class AvailabilityPageViewModel
{
    public VeterinarianDto Veterinarian { get; set; } = null!;
    public List<AvailabilityDto> Availabilities { get; set; } = new();
    public AvailabilityInputDto NewAvailability { get; set; } = new();
}