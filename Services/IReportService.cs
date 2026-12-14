using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IReportService
{
    Task<ServiceResult<ServiceReportDto>> GetServiceReportAsync(DateOnly? from, DateOnly? to);
}