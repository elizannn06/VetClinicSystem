namespace VetClinicSystem.DTOs;

public record ServiceReportDto(
    DateOnly? From,
    DateOnly? To,
    int TotalAppointments,
    decimal TotalRevenue,
    List<ServiceReportRowDto> Rows);