using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly VaccinationDate { get; set; }
    public DateOnly? NextDoseDate { get; set; }
}