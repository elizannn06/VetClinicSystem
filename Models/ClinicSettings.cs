using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class ClinicSettings
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "Veteriner Kliniği";

    public TimeOnly OpenTime { get; set; } = new(9, 0);
    public TimeOnly CloseTime { get; set; } = new(18, 0);

    // DayOfWeek sayıları: "1,2,3,4,5" = Pzt-Cuma
    [Required]
    public string WorkingDays { get; set; } = "1,2,3,4,5";
}