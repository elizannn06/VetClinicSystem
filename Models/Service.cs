using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(5, 480, ErrorMessage = "Süre 5-480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret geçersiz.")]
    public decimal Price { get; set; }

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
}