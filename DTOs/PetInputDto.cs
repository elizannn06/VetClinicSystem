using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.DTOs;

public class PetInputDto
{
    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Breed { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    public DateOnly BirthDate { get; set; }

    [Range(0.1, 500, ErrorMessage = "Kilo 0.1-500 arasında olmalıdır.")]
    public decimal Weight { get; set; }
}