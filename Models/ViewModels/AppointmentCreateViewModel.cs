using VetClinicSystem.DTOs;

namespace VetClinicSystem.Models.ViewModels;

public class AppointmentCreateViewModel
{
    public int? AppointmentId { get; set; }
    public AppointmentInputDto Input { get; set; } = new();
    public DateOnly Date { get; set; }
    public List<PetDto> Pets { get; set; } = new();
    public List<ServiceDto> Services { get; set; } = new();
}