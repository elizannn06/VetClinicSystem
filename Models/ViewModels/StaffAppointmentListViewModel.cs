using VetClinicSystem.DTOs;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Models.ViewModels;

public class StaffAppointmentListViewModel
{
    public List<StaffAppointmentDto> Items { get; set; } = new();
    public AppointmentStatus? Filter { get; set; }
    // Ortak tablodaki butonların hangi controller'a gideceğini belirler
    public string ControllerName { get; set; } = string.Empty;
}