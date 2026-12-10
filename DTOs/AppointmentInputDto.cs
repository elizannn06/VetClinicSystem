using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.DTOs;

public class AppointmentInputDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hekim ve saat seçiniz.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu saati seçiniz.")]
    public DateTime? StartTime { get; set; }
}