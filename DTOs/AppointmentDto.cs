using VetClinicSystem.Models.Enums;

namespace VetClinicSystem.DTOs;

public record AppointmentDto(
    int Id,
    int PetId,
    string PetName,
    int ServiceId,
    string ServiceName,
    int VeterinarianId,
    string VeterinarianName,
    DateTime StartTime,
    DateTime EndTime,
    int DurationMinutes,
    decimal Price,
    AppointmentStatus Status,
    string? ExaminationNote);