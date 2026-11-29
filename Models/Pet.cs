using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Pet
{
    public int Id { get; set; }

    [Required]
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Breed { get; set; }

    public DateOnly BirthDate { get; set; }

    [Range(0.1, 500, ErrorMessage = "Kilo 0.1-500 arasında olmalıdır.")]
    public decimal Weight { get; set; }

    public string? PhotoPath { get; set; }

    public ICollection<VaccinationRecord> VaccinationRecords { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}