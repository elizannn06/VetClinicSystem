using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.DTOs;

public class VeterinarianInputDto
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    public string Email { get; set; } = string.Empty;

    // Yalnızca eklerken kullanılır
    public string? Password { get; set; }

    [StringLength(200)]
    public string? Specialties { get; set; }

    public bool IsActive { get; set; } = true;

    public List<int> ServiceIds { get; set; } = new();
}