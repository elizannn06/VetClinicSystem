using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.DTOs;

public record StaffAppointmentDto(
    int Id,
    string PetName,
    string PetSpecies,
    string OwnerName,
    string ServiceName,
    string VeterinarianName,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? ExaminationNote);