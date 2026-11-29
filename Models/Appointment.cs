using System.ComponentModel.DataAnnotations;
using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.Models;

public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    // Randevu anındaki değerlerin kopyası (hizmet sonradan değişse de geçmiş bozulmaz)
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }

    [StringLength(1000)]
    public string? ExaminationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}