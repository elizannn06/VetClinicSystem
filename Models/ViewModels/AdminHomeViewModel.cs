namespace VetClinicSystem.Models.ViewModels;

public class AdminHomeViewModel
{
    public string ClinicName { get; set; } = string.Empty;
    public string WorkingHours { get; set; } = string.Empty;
    public int ServiceCount { get; set; }
    public int ActiveVeterinarianCount { get; set; }
}