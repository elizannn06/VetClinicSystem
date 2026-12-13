using VetClinicSystem.DTOs;

namespace VetClinicSystem.Models.ViewModels;

public class VetAppointmentDetailsViewModel
{
    public StaffAppointmentDto Appointment { get; set; } = null!;
    public ExaminationNoteInputDto Note { get; set; } = new();
}