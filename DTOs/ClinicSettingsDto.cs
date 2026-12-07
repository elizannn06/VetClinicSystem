using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.DTOs;

public class ClinicSettingsDto
{
    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    public TimeOnly OpenTime { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    public TimeOnly CloseTime { get; set; }

    // DayOfWeek sayıları: 0 = Pazar, 1 = Pazartesi ... 6 = Cumartesi
    public List<int> WorkingDays { get; set; } = new();
}