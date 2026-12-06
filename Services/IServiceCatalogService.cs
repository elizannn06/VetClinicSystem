using VetClinicSystem.DTOs;

namespace VetClinicSystem.Services;

public interface IServiceCatalogService
{
    Task<List<ServiceDto>> GetAllAsync();
    Task<ServiceDto?> GetByIdAsync(int id);
    Task<ServiceResult<ServiceDto>> CreateAsync(ServiceInputDto input);
    Task<ServiceResult> UpdateAsync(int id, ServiceInputDto input);
    Task<ServiceResult> DeleteAsync(int id);
}