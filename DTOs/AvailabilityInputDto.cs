using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.DTOs;

public class AvailabilityInputDto
{
    [Required(ErrorMessage = "Gün seçiniz.")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    public TimeOnly StartTime { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    public TimeOnly EndTime { get; set; }
}