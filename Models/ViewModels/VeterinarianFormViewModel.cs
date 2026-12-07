using VetClinicSystem.DTOs;

namespace VetClinicSystem.Models.ViewModels;

public class VeterinarianFormViewModel
{
    public VeterinarianInputDto Input { get; set; } = new();
    public List<ServiceDto> AllServices { get; set; } = new();
}