using VetClinicSystem.DTOs;

namespace VetClinicSystem.Models.ViewModels;

public class HomeViewModel
{
    public string ClinicName { get; set; } = string.Empty;
    public string WorkingHours { get; set; } = string.Empty;
    public string WorkingDays { get; set; } = string.Empty;
    public List<ServiceDto> Services { get; set; } = new();
    public List<VeterinarianSummaryDto> Veterinarians { get; set; } = new();
}