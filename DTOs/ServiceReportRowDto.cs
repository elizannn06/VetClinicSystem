namespace VetClinicSystem.DTOs;

public record ServiceReportRowDto(int ServiceId, string ServiceName, int AppointmentCount, decimal Revenue);
