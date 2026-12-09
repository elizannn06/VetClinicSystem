using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.DTOs;

public class VaccinationInputDto
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı tarihi zorunludur.")]
    public DateOnly VaccinationDate { get; set; }

    public DateOnly? NextDoseDate { get; set; }
}